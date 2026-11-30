import { StorageSerializers, useLocalStorage } from "@vueuse/core";
import { defineStore } from "pinia";
import { computed } from "vue";

/**
 * A company workspace, identified only by its company name. The backend resolves
 * the name to its tenant at sign-in; the app never sees a tenant id.
 */
export interface Workspace {
  companyName: string;
}

export interface RememberedWorkspace extends Workspace {
  lastEmail?: string;
  lastUsedAt: number;
}

const MAX_REMEMBERED = 5;
const keyOf = (companyName: string) => companyName.trim().toLowerCase();

export const useWorkspaceStore = defineStore("workspaces", () => {
  const remembered = useLocalStorage<RememberedWorkspace[]>("um.workspaces", [], {
    serializer: StorageSerializers.object,
  });

  // Entries saved by older versions may carry extra fields; keep only what we use.
  const recent = computed<RememberedWorkspace[]>(() =>
    (remembered.value ?? [])
      .filter((w) => typeof w?.companyName === "string" && w.companyName.trim())
      .map(({ companyName, lastEmail, lastUsedAt }) => ({ companyName, lastEmail, lastUsedAt }))
      .sort((a, b) => b.lastUsedAt - a.lastUsedAt),
  );

  /** Saves the canonical company name (as returned by the server) after a sign-in. */
  function remember(workspace: Workspace, lastEmail?: string): void {
    const key = keyOf(workspace.companyName);
    const existing = recent.value.find((w) => keyOf(w.companyName) === key);
    const next: RememberedWorkspace = {
      companyName: workspace.companyName.trim(),
      lastEmail: lastEmail ?? existing?.lastEmail,
      lastUsedAt: Date.now(),
    };
    remembered.value = [next, ...recent.value.filter((w) => keyOf(w.companyName) !== key)].slice(
      0,
      MAX_REMEMBERED,
    );
  }

  function forget(companyName: string): void {
    const key = keyOf(companyName);
    remembered.value = recent.value.filter((w) => keyOf(w.companyName) !== key);
  }

  function findByName(companyName: string): RememberedWorkspace | undefined {
    const key = keyOf(companyName);
    return recent.value.find((w) => keyOf(w.companyName) === key);
  }

  return { recent, remember, forget, findByName };
});
