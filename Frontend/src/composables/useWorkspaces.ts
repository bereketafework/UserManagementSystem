// The signed-in account's workspaces and switching between them without a password.

import { useQuery } from "@tanstack/vue-query";
import { computed, readonly, ref } from "vue";
import { useRoute, useRouter } from "vue-router";
import { toast } from "vue-sonner";

import { getErrorMessage } from "@/lib/api/errors";
import { accountApi } from "@/lib/api/services";
import { useBrandingStore } from "@/stores/branding";
import { useSessionStore } from "@/stores/session";
import { useUiStore } from "@/stores/ui";
import { useUserActionsStore } from "@/stores/userActions";

export const accountKeys = {
  workspaces: () => ["account", "workspaces"] as const,
};

const sameName = (a?: string | null, b?: string | null) =>
  !!a && !!b && a.trim().toLowerCase() === b.trim().toLowerCase();

// Shared by every switcher on screen (header and sidebar menus).
const switchingTo = ref<string | null>(null);

export function useWorkspaceSwitcher() {
  const session = useSessionStore();
  const branding = useBrandingStore();
  const ui = useUiStore();
  const actions = useUserActionsStore();
  const route = useRoute();
  const router = useRouter();

  const query = useQuery({
    queryKey: accountKeys.workspaces(),
    queryFn: () => accountApi.workspaces(),
    enabled: computed(() => session.isAuthenticated),
    staleTime: 5 * 60_000,
  });

  const workspaces = computed(() =>
    [...(query.data.value ?? [])].sort((a, b) => a.companyName.localeCompare(b.companyName)),
  );
  /** The switcher only appears for accounts in more than one workspace. */
  const canSwitch = computed(() => workspaces.value.length > 1);

  function isCurrent(companyName: string): boolean {
    return sameName(companyName, session.workspace?.companyName);
  }

  async function switchTo(companyName: string): Promise<void> {
    if (switchingTo.value || isCurrent(companyName)) return;
    switchingTo.value = companyName;
    const toastId = toast.loading(`Switching to ${companyName}…`);
    try {
      const result = await session.switchWorkspace(companyName);
      // Close anything that belonged to the previous workspace.
      ui.closeUser();
      ui.commandOpen = false;
      ui.mobileNavOpen = false;
      actions.formOpen = false;
      actions.clearPending();
      // Show the new company's look right away if this device has seen it before.
      branding.previewCompany(result.companyName);

      // Stay on the same page when it is allowed here; filters (role ids...) belong to
      // the previous workspace, so they are dropped.
      const required = route.meta.requiresPermission;
      await router.replace(
        required && !session.can(required) ? { name: "dashboard" } : { path: route.path },
      );
      toast.success(`Switched to ${result.companyName}`, { id: toastId });
    } catch (error) {
      toast.error("Couldn't switch workspace", {
        id: toastId,
        description: getErrorMessage(error),
      });
    } finally {
      switchingTo.value = null;
    }
  }

  return {
    workspaces,
    canSwitch,
    isCurrent,
    switchingTo: readonly(switchingTo),
    switchTo,
  };
}
