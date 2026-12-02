// TanStack Query hooks for users: caching, background refresh and cache invalidation
// after every change, so all screens stay in sync without manual reloads.

import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/vue-query";
import { computed, toValue, type MaybeRefOrGetter } from "vue";

import { usersApi } from "@/lib/api/services";
import { PERMISSIONS, SYSTEM_ROLES } from "@/lib/permissions";
import { useSessionStore } from "@/stores/session";
import type { CreateUserRequest, ListUsersParams, UpdateUserRequest, UserDto } from "@/types/api";

export const userKeys = {
  all: ["users"] as const,
  lists: () => [...userKeys.all, "list"] as const,
  list: (params: ListUsersParams) => [...userKeys.lists(), params] as const,
  detail: (id: string) => [...userKeys.all, "detail", id] as const,
  me: () => [...userKeys.all, "me"] as const,
  stats: () => [...userKeys.all, "stats"] as const,
};

export interface UserStats {
  total: number;
  active: number;
  inactive: number;
  administrators: number;
  /** Everyone without the Administrator role. */
  others: number;
}

export function useUsersQuery(
  params: MaybeRefOrGetter<ListUsersParams>,
  enabled: MaybeRefOrGetter<boolean> = true,
) {
  return useQuery({
    queryKey: computed(() => userKeys.list(toValue(params))),
    queryFn: () => usersApi.list(toValue(params)),
    placeholderData: keepPreviousData,
    enabled: computed(() => toValue(enabled)),
  });
}

export function useUserQuery(id: MaybeRefOrGetter<string | null>) {
  const queryClient = useQueryClient();
  return useQuery({
    queryKey: computed(() => userKeys.detail(toValue(id) ?? "")),
    queryFn: () => usersApi.get(toValue(id)!),
    enabled: computed(() => !!toValue(id)),
    // Show the row we already have from a list while the fresh copy loads.
    placeholderData: () => {
      const target = toValue(id);
      if (!target) return undefined;
      for (const [, page] of queryClient.getQueriesData<{ items: UserDto[] }>({
        queryKey: userKeys.lists(),
      })) {
        const hit = page?.items.find((u) => u.id === target);
        if (hit) return hit;
      }
      return undefined;
    },
  });
}

export function useMeQuery() {
  const session = useSessionStore();
  return useQuery({
    queryKey: userKeys.me(),
    queryFn: async () => {
      const requestedWith = session.token;
      const me = await usersApi.me();
      // Ignore a response that arrives after a workspace switch.
      if (session.token === requestedWith) {
        session.updateProfile({ fullName: me.fullName, roles: me.roles, email: me.email });
      }
      return me;
    },
  });
}

/** Needs permission to read users; disabled (no data) otherwise. */
export function useUserStatsQuery() {
  const session = useSessionStore();
  return useQuery({
    queryKey: userKeys.stats(),
    queryFn: async (): Promise<UserStats> => {
      const [total, active, inactive, administrators] = await Promise.all([
        usersApi.count(),
        usersApi.count({ isActive: true }),
        usersApi.count({ isActive: false }),
        usersApi.count({ roleId: SYSTEM_ROLES.administrator }),
      ]);
      return {
        total,
        active,
        inactive,
        administrators,
        others: Math.max(total - administrators, 0),
      };
    },
    enabled: computed(() => session.can(PERMISSIONS.usersRead)),
  });
}

function useInvalidateUsers() {
  const queryClient = useQueryClient();
  return (updated?: UserDto) => {
    if (updated) queryClient.setQueryData(userKeys.detail(updated.id), updated);
    return queryClient.invalidateQueries({ queryKey: userKeys.all });
  };
}

export function useCreateUser() {
  const invalidate = useInvalidateUsers();
  return useMutation({
    mutationFn: (body: CreateUserRequest) => usersApi.create(body),
    onSuccess: (user) => invalidate(user),
  });
}

export function useUpdateUser() {
  const invalidate = useInvalidateUsers();
  const session = useSessionStore();
  return useMutation({
    mutationFn: ({ id, body }: { id: string; body: UpdateUserRequest }) =>
      usersApi.update(id, body),
    onSuccess: (user) => {
      if (user.id === session.userId) session.updateProfile({ fullName: user.fullName });
      return invalidate(user);
    },
  });
}

export function useDeleteUser() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => usersApi.remove(id),
    onSuccess: (_data, id) => {
      queryClient.removeQueries({ queryKey: userKeys.detail(id) });
      return queryClient.invalidateQueries({ queryKey: userKeys.all });
    },
  });
}

export function useResendInvite() {
  const invalidate = useInvalidateUsers();
  return useMutation({
    mutationFn: (id: string) => usersApi.resendInvite(id),
    onSuccess: (user) => invalidate(user),
  });
}
