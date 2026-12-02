// TanStack Query hooks for the signed-in person's access and the permission catalog.

import { useQuery } from "@tanstack/vue-query";
import { computed, toValue, type MaybeRefOrGetter } from "vue";

import { accessApi } from "@/lib/api/services";
import { useSessionStore } from "@/stores/session";

export const accessKeys = {
  all: ["access"] as const,
  me: () => [...accessKeys.all, "me"] as const,
  permissions: () => [...accessKeys.all, "permissions"] as const,
};

/**
 * Live roles, effective permissions and products (GET /access/me). Every result also
 * refreshes the session's permission checks, which start from the token's snapshot.
 */
export function useAccessQuery() {
  const session = useSessionStore();
  return useQuery({
    queryKey: accessKeys.me(),
    queryFn: () => session.loadAccess(),
    enabled: computed(() => session.isAuthenticated),
  });
}

/** Every permission grouped by product, with whether the company subscribes to it. */
export function usePermissionCatalogQuery(enabled: MaybeRefOrGetter<boolean> = true) {
  return useQuery({
    queryKey: accessKeys.permissions(),
    queryFn: accessApi.permissions,
    enabled: computed(() => toValue(enabled)),
    staleTime: 5 * 60_000,
  });
}
