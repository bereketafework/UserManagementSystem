import { StorageSerializers, useLocalStorage } from "@vueuse/core";
import { jwtDecode } from "jwt-decode";
import { defineStore } from "pinia";
import { computed, ref, watch } from "vue";

import { authApi } from "@/lib/api/services";
import { queryClient } from "@/lib/query";
import type { UserRole } from "@/types/api";

import { useWorkspaceStore, type Workspace } from "./workspaces";

interface AccessClaims {
  exp?: number;
  role?: string;
  token_use?: string;
  user_id?: string;
}

export interface SessionProfile {
  userId: string;
  companyName: string;
  email: string;
  fullName: string;
  role: UserRole;
}

/** A user who signed in with a one-time password and still has to choose a password. */
export interface PendingSetup {
  workspace: Workspace;
  email: string;
  oneTimePassword: string;
  message?: string;
}

export type SignInResult =
  { status: "signed-in"; fullName: string } | { status: "password-setup-required" };

export type SessionEndReason = "signed-out" | "expired" | "unauthorized";

const ADMIN_ROLE_CLAIM = "tenant_admin";
// setTimeout cannot schedule further out than ~24.8 days.
const MAX_TIMER_MS = 2_147_483_647;

function decode(token: string | null): AccessClaims | null {
  if (!token) return null;
  try {
    return jwtDecode<AccessClaims>(token);
  } catch {
    return null;
  }
}

export const useSessionStore = defineStore("session", () => {
  const token = useLocalStorage<string | null>("um.token", null);
  const profile = useLocalStorage<SessionProfile | null>("um.profile", null, {
    serializer: StorageSerializers.object,
  });
  const pendingSetup = ref<PendingSetup | null>(null);
  const endReason = ref<SessionEndReason | null>(null);

  const claims = computed(() => decode(token.value));
  const expiresAt = computed(() => (claims.value?.exp ? claims.value.exp * 1000 : null));

  /** Only full access tokens may use the app (not password-reset tokens). */
  const isAuthenticated = computed(
    () =>
      !!claims.value &&
      !!profile.value &&
      (!claims.value.token_use || claims.value.token_use === "access"),
  );

  const isAdmin = computed(() =>
    claims.value?.role ? claims.value.role === ADMIN_ROLE_CLAIM : profile.value?.role === "Admin",
  );

  const userId = computed(() => claims.value?.user_id ?? profile.value?.userId ?? null);
  const workspace = computed<Workspace | null>(() =>
    profile.value ? { companyName: profile.value.companyName } : null,
  );

  /** Checked by the router on every navigation (computed values do not track time). */
  function isSessionValid(): boolean {
    if (!isAuthenticated.value) return false;
    if (expiresAt.value && Date.now() >= expiresAt.value) {
      end("expired");
      return false;
    }
    return true;
  }

  async function signIn(target: Workspace, email: string, password: string): Promise<SignInResult> {
    const data = await authApi.login({
      companyName: target.companyName.trim(),
      email: email.trim(),
      password,
    });
    const workspaces = useWorkspaceStore();
    // The server returns the canonical spelling of the company name.
    const resolved: Workspace = { companyName: data.companyName };
    workspaces.remember(resolved, data.email);

    if (data.requiresPasswordChange) {
      // The reset token cannot access company resources; keep the OTP in memory only
      // so the set-password form can be prefilled.
      pendingSetup.value = {
        workspace: resolved,
        email: data.email,
        oneTimePassword: password,
        message: data.message,
      };
      return { status: "password-setup-required" };
    }

    queryClient.clear();
    endReason.value = null;
    profile.value = {
      userId: data.userId,
      companyName: data.companyName,
      email: data.email,
      fullName: data.fullName,
      role: data.role,
    };
    token.value = data.accessToken;
    pendingSetup.value = null;
    return { status: "signed-in", fullName: data.fullName };
  }

  async function changePassword(
    target: Workspace,
    email: string,
    currentPassword: string,
    newPassword: string,
  ) {
    const result = await authApi.changePassword({
      companyName: target.companyName.trim(),
      email: email.trim(),
      currentPassword,
      newPassword,
    });
    pendingSetup.value = null;
    return result;
  }

  function updateProfile(
    patch: Partial<Pick<SessionProfile, "fullName" | "role" | "email">>,
  ): void {
    if (profile.value) profile.value = { ...profile.value, ...patch };
  }

  function end(reason: SessionEndReason = "signed-out"): void {
    endReason.value = reason;
    token.value = null;
    profile.value = null;
    queryClient.clear();
  }

  // Sign out automatically the moment the token expires.
  let expiryTimer: ReturnType<typeof setTimeout> | undefined;
  watch(
    expiresAt,
    (at) => {
      clearTimeout(expiryTimer);
      if (!at) return;
      const delay = Math.min(Math.max(at - Date.now(), 0), MAX_TIMER_MS);
      expiryTimer = setTimeout(() => {
        if (token.value && expiresAt.value && Date.now() >= expiresAt.value) end("expired");
      }, delay);
    },
    { immediate: true },
  );

  return {
    token,
    profile,
    pendingSetup,
    endReason,
    claims,
    expiresAt,
    isAuthenticated,
    isAdmin,
    userId,
    workspace,
    isSessionValid,
    signIn,
    changePassword,
    updateProfile,
    end,
  };
});
