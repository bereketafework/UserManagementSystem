import { StorageSerializers, useLocalStorage } from "@vueuse/core";
import { jwtDecode } from "jwt-decode";
import { defineStore } from "pinia";
import { computed, ref, shallowRef, watch } from "vue";

import { ApiError } from "@/lib/api/errors";
import { accessApi, accountApi, authApi } from "@/lib/api/services";
import { queryClient } from "@/lib/query";
import type { AccessMeDto, LoginResponse, RoleRef } from "@/types/api";

import { useWorkspaceStore, type Workspace } from "./workspaces";

interface AccessClaims {
  exp?: number;
  /** "access", "workspace_selection" or "password_reset": only "access" signs in. */
  token_use?: string;
  user_id?: string;
  tenant_id?: string;
  email?: string;
  /** Snapshot taken when the token was issued; a single value may be a plain string. */
  permissions?: string | string[];
  products?: string | string[];
}

export interface SessionProfile {
  userId: string;
  companyName: string;
  email: string;
  fullName: string;
  /** Roles in the current workspace. */
  roles: RoleRef[];
}

/** A person who signed in with a one-time password and still has to choose a password. */
export interface PendingSetup {
  email: string;
  oneTimePassword: string;
  /** The workspace they were signing in to, when they picked one. */
  companyName?: string | null;
  message?: string;
}

/** Credentials were accepted, but the account belongs to several workspaces. */
export interface PendingWorkspaceSelection {
  email: string;
  fullName: string;
  workspaces: Workspace[];
  expiresAt: number;
}

export type SignedIn = { status: "signed-in"; fullName: string; companyName: string };

export type SignInResult =
  | SignedIn
  | { status: "password-setup-required" }
  | { status: "workspace-selection-required"; workspaces: Workspace[] };

export type SessionEndReason = "signed-out" | "expired" | "unauthorized";

// setTimeout cannot schedule further out than ~24.8 days.
const MAX_TIMER_MS = 2_147_483_647;
const SELECTION_FALLBACK_MS = 10 * 60_000;
const SELECTION_EXPIRED = "Your sign-in timed out. Please sign in again.";

function decode(token: string | null): AccessClaims | null {
  if (!token) return null;
  try {
    return jwtDecode<AccessClaims>(token);
  } catch {
    return null;
  }
}

function toList(value: string | string[] | null | undefined): string[] {
  if (Array.isArray(value)) return value.filter((v): v is string => typeof v === "string");
  return typeof value === "string" && value ? [value] : [];
}

function expiryOf(response: LoginResponse): number {
  const exp = decode(response.accessToken)?.exp;
  if (exp) return exp * 1000;
  const parsed = Date.parse(response.expiresAt);
  return Number.isNaN(parsed) ? Date.now() + SELECTION_FALLBACK_MS : parsed;
}

export const useSessionStore = defineStore("session", () => {
  const token = useLocalStorage<string | null>("um.token", null);
  const profile = useLocalStorage<SessionProfile | null>("um.profile", null, {
    serializer: StorageSerializers.object,
  });
  const pendingSetup = ref<PendingSetup | null>(null);
  const pendingSelection = ref<PendingWorkspaceSelection | null>(null);
  // The workspace-selection token stays in memory, inside this store (never persisted).
  let selectionToken: string | null = null;
  const endReason = ref<SessionEndReason | null>(null);
  /** Live access (GET /access/me). Until it loads, the token's snapshot is used. */
  const access = shallowRef<AccessMeDto | null>(null);

  const claims = computed(() => decode(token.value));
  const expiresAt = computed(() => (claims.value?.exp ? claims.value.exp * 1000 : null));

  /** Only access tokens sign in (not workspace-selection or password-reset tokens). */
  const isAuthenticated = computed(
    () => !!claims.value && !!profile.value && claims.value.token_use === "access",
  );

  const userId = computed(() => claims.value?.user_id ?? profile.value?.userId ?? null);
  const workspace = computed<Workspace | null>(() =>
    profile.value ? { companyName: profile.value.companyName } : null,
  );
  const roles = computed<RoleRef[]>(() => profile.value?.roles ?? []);

  const permissions = computed(
    () => new Set(access.value ? access.value.permissions : toList(claims.value?.permissions)),
  );
  const products = computed(
    () =>
      new Set(
        (access.value
          ? access.value.products.filter((p) => p.accessible).map((p) => p.code)
          : toList(claims.value?.products)
        ).map((code) => code.toLowerCase()),
      ),
  );

  /** Effective permission in the current workspace (role ∩ subscribed products). */
  function can(permission: string): boolean {
    return isAuthenticated.value && permissions.value.has(permission);
  }

  /** The company subscribes to the product and this person has a permission in it. */
  function canAccessProduct(code: string): boolean {
    return isAuthenticated.value && products.value.has(code.toLowerCase());
  }

  /** Checked by the router on every navigation (computed values do not track time). */
  function isSessionValid(): boolean {
    if (!isAuthenticated.value) return false;
    if (expiresAt.value && Date.now() >= expiresAt.value) {
      end("expired");
      return false;
    }
    return true;
  }

  function cancelWorkspaceSelection(): void {
    pendingSelection.value = null;
    selectionToken = null;
  }

  /** True while a workspace can still be picked with the selection token. */
  function isSelectionPending(): boolean {
    if (pendingSelection.value && selectionToken && Date.now() < pendingSelection.value.expiresAt) {
      return true;
    }
    cancelWorkspaceSelection();
    return false;
  }

  /** Makes an access-token response the current session. */
  function establish(response: LoginResponse): SignedIn {
    const companyName = response.companyName?.trim();
    if (!companyName || decode(response.accessToken)?.token_use !== "access") {
      throw new Error("Sign-in failed. Please try again.");
    }
    queryClient.clear();
    endReason.value = null;
    access.value = null;
    pendingSetup.value = null;
    cancelWorkspaceSelection();
    profile.value = {
      userId: response.userId,
      companyName,
      email: response.email,
      fullName: response.fullName,
      roles: response.roles ?? [],
    };
    token.value = response.accessToken;
    // Remembered on this device, so the next sign-in goes straight to this workspace.
    useWorkspaceStore().remember({ companyName }, response.email);
    return { status: "signed-in", fullName: response.fullName, companyName };
  }

  /** `companyName` is optional: without it, an account in several companies must pick one. */
  async function signIn(
    email: string,
    password: string,
    companyName?: string | null,
  ): Promise<SignInResult> {
    const target = companyName?.trim() || undefined;
    const response = await authApi.login({ email: email.trim(), password, companyName: target });

    if (response.requiresPasswordChange) {
      // The reset token cannot access anything; keep the OTP in memory only so the
      // set-password form can be prefilled.
      cancelWorkspaceSelection();
      pendingSetup.value = {
        email: response.email,
        oneTimePassword: password,
        companyName: target ?? null,
        message: response.message,
      };
      return { status: "password-setup-required" };
    }

    if (response.requiresWorkspaceSelection) {
      const workspaces = (response.workspaces ?? [])
        .filter((w) => w?.companyName)
        .map((w) => ({ companyName: w.companyName }));
      pendingSetup.value = null;
      selectionToken = response.accessToken;
      pendingSelection.value = {
        email: response.email,
        fullName: response.fullName,
        workspaces,
        expiresAt: expiryOf(response),
      };
      return { status: "workspace-selection-required", workspaces };
    }

    return establish(response);
  }

  /** Second sign-in step: picks one of the workspaces offered after the password check. */
  async function selectWorkspace(companyName: string): Promise<SignedIn> {
    const selection = isSelectionPending() ? selectionToken : null;
    if (!selection) throw new ApiError(SELECTION_EXPIRED, { status: 401 });
    try {
      const response = await accountApi.selectWorkspace(
        { companyName: companyName.trim() },
        selection,
      );
      return establish(response);
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        cancelWorkspaceSelection();
        throw new ApiError(SELECTION_EXPIRED, { status: 401 });
      }
      throw error;
    }
  }

  /**
   * Moves the signed-in person to another of their workspaces without a password.
   * Clears every cached query and swaps the token and profile.
   */
  async function switchWorkspace(companyName: string): Promise<SignedIn> {
    if (!isAuthenticated.value) throw new Error("Sign in to switch workspaces.");
    const response = await accountApi.selectWorkspace({ companyName: companyName.trim() });
    return establish(response);
  }

  async function changePassword(email: string, currentPassword: string, newPassword: string) {
    const result = await authApi.changePassword({
      email: email.trim(),
      currentPassword,
      newPassword,
    });
    pendingSetup.value = null;
    return result;
  }

  /** Refreshes roles and permissions from GET /access/me (ignored if the session changed). */
  async function loadAccess(): Promise<AccessMeDto> {
    const requestedWith = token.value;
    const me = await accessApi.me();
    if (token.value === requestedWith && isAuthenticated.value) {
      access.value = me;
      updateProfile({ roles: me.roles });
    }
    return me;
  }

  function updateProfile(
    patch: Partial<Pick<SessionProfile, "fullName" | "email" | "roles">>,
  ): void {
    if (profile.value) profile.value = { ...profile.value, ...patch };
  }

  function end(reason: SessionEndReason = "signed-out"): void {
    endReason.value = reason;
    token.value = null;
    profile.value = null;
    access.value = null;
    cancelWorkspaceSelection();
    queryClient.clear();
  }

  // Another tab switched workspace (or signed in as someone else): never keep data
  // cached for the previous workspace.
  watch(
    () =>
      profile.value ? `${profile.value.userId}|${profile.value.companyName}`.toLowerCase() : null,
    (next, previous) => {
      if (previous && next !== previous) {
        access.value = null;
        queryClient.clear();
      }
    },
    { flush: "sync" },
  );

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
    pendingSelection,
    endReason,
    access,
    claims,
    expiresAt,
    isAuthenticated,
    userId,
    workspace,
    roles,
    can,
    canAccessProduct,
    isSessionValid,
    isSelectionPending,
    cancelWorkspaceSelection,
    signIn,
    selectWorkspace,
    switchWorkspace,
    changePassword,
    loadAccess,
    updateProfile,
    end,
  };
});
