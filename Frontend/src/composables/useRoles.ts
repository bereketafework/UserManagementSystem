// TanStack Query hooks for company roles. Changing a role can change role names shown
// on users and the signed-in person's own permissions, so those caches refresh too.

import { useMutation, useQuery, useQueryClient } from "@tanstack/vue-query";
import { computed, toValue, type MaybeRefOrGetter } from "vue";

import { rolesApi } from "@/lib/api/services";
import type { RoleDto, SaveRoleRequest } from "@/types/api";

import { accessKeys } from "./useAccess";
import { userKeys } from "./useUsers";

export const roleKeys = {
  all: ["roles"] as const,
  list: () => [...roleKeys.all, "list"] as const,
};

/** Administrator first, then the other system roles, then custom roles by name. */
function byImportance(a: RoleDto, b: RoleDto): number {
  return (
    Number(b.grantsAllPermissions) - Number(a.grantsAllPermissions) ||
    Number(b.isSystem) - Number(a.isSystem) ||
    a.name.localeCompare(b.name)
  );
}

export function useRolesQuery(enabled: MaybeRefOrGetter<boolean> = true) {
  return useQuery({
    queryKey: roleKeys.list(),
    queryFn: async () => (await rolesApi.list()).sort(byImportance),
    enabled: computed(() => toValue(enabled)),
    staleTime: 60_000,
  });
}

function useInvalidateRoles() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: roleKeys.all }),
      queryClient.invalidateQueries({ queryKey: userKeys.all }),
      queryClient.invalidateQueries({ queryKey: accessKeys.me() }),
    ]);
}

export function useCreateRole() {
  const invalidate = useInvalidateRoles();
  return useMutation({
    mutationFn: (body: SaveRoleRequest) => rolesApi.create(body),
    onSuccess: () => invalidate(),
  });
}

export function useUpdateRole() {
  const invalidate = useInvalidateRoles();
  return useMutation({
    mutationFn: ({ id, body }: { id: string; body: SaveRoleRequest }) => rolesApi.update(id, body),
    onSuccess: () => invalidate(),
  });
}

export function useDeleteRole() {
  const invalidate = useInvalidateRoles();
  return useMutation({
    mutationFn: (id: string) => rolesApi.remove(id),
    onSuccess: () => invalidate(),
  });
}
