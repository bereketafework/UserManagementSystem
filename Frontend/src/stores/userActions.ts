import { defineStore } from "pinia";
import { ref } from "vue";

import type { UserDto } from "@/types/api";

export type UserActionKind = "delete" | "resend" | "deactivate" | "activate";

/**
 * Lets any screen (table, details sheet, command palette, dashboard) trigger the same
 * user dialogs. They are rendered once by <UserActionsHost /> in the app shell.
 */
export const useUserActionsStore = defineStore("userActions", () => {
  const formOpen = ref(false);
  const editing = ref<UserDto | null>(null);
  const pending = ref<{ kind: UserActionKind; user: UserDto } | null>(null);

  function invite(): void {
    editing.value = null;
    formOpen.value = true;
  }

  function edit(user: UserDto): void {
    editing.value = user;
    formOpen.value = true;
  }

  function request(kind: UserActionKind, user: UserDto): void {
    pending.value = { kind, user };
  }

  function clearPending(): void {
    pending.value = null;
  }

  return { formOpen, editing, pending, invite, edit, request, clearPending };
});
