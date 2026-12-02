<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { toast } from "vue-sonner";

import ConfirmDialog from "@/components/shared/ConfirmDialog.vue";
import { useDeleteUser, useResendInvite, useUpdateUser } from "@/composables/useUsers";
import { getErrorMessage } from "@/lib/api/errors";
import { useSessionStore } from "@/stores/session";
import { useUiStore } from "@/stores/ui";
import { useUserActionsStore, type UserActionKind } from "@/stores/userActions";
import type { UserDto } from "@/types/api";

import UserFormDialog from "./UserFormDialog.vue";

const actions = useUserActionsStore();
const ui = useUiStore();
const session = useSessionStore();

const deleteUser = useDeleteUser();
const resendInvite = useResendInvite();
const updateUser = useUpdateUser();

// Keep the last request on screen while the dialog animates closed.
const shown = ref<{ kind: UserActionKind; user: UserDto } | null>(null);
watch(
  () => actions.pending,
  (value) => {
    if (value) shown.value = value;
  },
);

const busy = computed(
  () => deleteUser.isPending.value || resendInvite.isPending.value || updateUser.isPending.value,
);

const confirmOpen = computed({
  get: () => !!actions.pending,
  set: (value) => {
    if (!value && !busy.value) actions.clearPending();
  },
});

const company = computed(() => session.workspace?.companyName ?? "the workspace");

const copy = computed(() => {
  const user = shown.value?.user;
  switch (shown.value?.kind) {
    case "delete":
      return {
        title: `Remove ${user?.fullName} from ${company.value}?`,
        description: `They lose access to ${company.value} immediately. Their account and any other workspaces they belong to are not affected.`,
        confirm: "Remove",
        tone: "destructive" as const,
      };
    case "deactivate":
      return {
        title: `Deactivate ${user?.fullName}?`,
        description: "They won't be able to sign in until you reactivate them. Nothing is deleted.",
        confirm: "Deactivate",
        tone: "destructive" as const,
      };
    case "activate":
      return {
        title: `Reactivate ${user?.fullName}?`,
        description: "They'll be able to sign in again with their existing password.",
        confirm: "Reactivate",
        tone: "default" as const,
      };
    default:
      return {
        title: "Send a new one-time password?",
        description: `${user?.email} gets a fresh one-time password by email. Any earlier one stops working.`,
        confirm: "Send invite",
        tone: "default" as const,
      };
  }
});

async function run(): Promise<void> {
  const request = actions.pending;
  if (!request) return;
  const { kind, user } = request;
  try {
    if (kind === "delete") {
      await deleteUser.mutateAsync(user.id);
      if (ui.activeUserId === user.id) ui.closeUser();
      toast.success("User removed", {
        description: `${user.fullName} no longer has access to ${company.value}.`,
      });
    } else if (kind === "resend") {
      await resendInvite.mutateAsync(user.id);
      toast.success("Invitation re-sent", {
        description: `A new one-time password is on its way to ${user.email}.`,
      });
    } else {
      const isActive = kind === "activate";
      await updateUser.mutateAsync({ id: user.id, body: { isActive } });
      toast.success(isActive ? "User reactivated" : "User deactivated", {
        description: isActive
          ? `${user.fullName} can sign in again.`
          : `${user.fullName} can no longer sign in.`,
      });
    }
    actions.clearPending();
  } catch (error) {
    toast.error("That didn't work", { description: getErrorMessage(error) });
  }
}
</script>

<template>
  <UserFormDialog v-model:open="actions.formOpen" :user="actions.editing" />

  <ConfirmDialog
    v-model:open="confirmOpen"
    :title="copy.title"
    :description="copy.description"
    :confirm-text="copy.confirm"
    :tone="copy.tone"
    :loading="busy"
    @confirm="run"
  />
</template>
