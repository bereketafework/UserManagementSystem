import { useLocalStorage } from "@vueuse/core";
import { defineStore } from "pinia";
import { ref } from "vue";

/** App-shell UI state shared between the sidebar, header, command palette and pages. */
export const useUiStore = defineStore("ui", () => {
  const sidebarCollapsed = useLocalStorage("um.sidebar-collapsed", false);
  const mobileNavOpen = ref(false);
  const commandOpen = ref(false);

  // The user-details sheet is keyed by ID in memory, so IDs never reach the URL.
  const activeUserId = ref<string | null>(null);

  function openUser(id: string): void {
    activeUserId.value = id;
  }

  function closeUser(): void {
    activeUserId.value = null;
  }

  return { sidebarCollapsed, mobileNavOpen, commandOpen, activeUserId, openUser, closeUser };
});
