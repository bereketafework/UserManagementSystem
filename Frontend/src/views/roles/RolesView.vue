<script setup lang="ts">
import {
  Ellipsis,
  Eye,
  Lock,
  Pencil,
  RefreshCw,
  ShieldCheck,
  ShieldPlus,
  Trash2,
  TriangleAlert,
  User,
  Users,
} from "@lucide/vue";
import { computed, ref } from "vue";
import { useRouter } from "vue-router";
import { toast } from "vue-sonner";

import ConfirmDialog from "@/components/shared/ConfirmDialog.vue";
import EmptyState from "@/components/shared/EmptyState.vue";
import PageHeader from "@/components/shared/PageHeader.vue";
import RoleFormDialog from "@/components/roles/RoleFormDialog.vue";
import {
  Badge,
  Button,
  Card,
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
  Skeleton,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  Tooltip,
} from "@/components/ui";
import { usePermissionCatalogQuery } from "@/composables/useAccess";
import { useDeleteRole, useRolesQuery } from "@/composables/useRoles";
import { getErrorMessage } from "@/lib/api/errors";
import { PERMISSIONS } from "@/lib/permissions";
import { cn, pluralize } from "@/lib/utils";
import { useSessionStore } from "@/stores/session";
import type { RoleDto } from "@/types/api";

const router = useRouter();
const session = useSessionStore();

const canManage = computed(() => session.can(PERMISSIONS.rolesManage));
const canSeeUsers = computed(() => session.can(PERMISSIONS.usersRead));

const { data: roles, isPending, isError, error, isFetching, refetch } = useRolesQuery();
// Product names for the permission summary ("Platform, ERP").
const { data: catalog } = usePermissionCatalogQuery();
const productNames = computed(
  () => new Map((catalog.value ?? []).map((g) => [g.productCode, g.productName])),
);

function productsOf(role: RoleDto): string {
  const codes = [...new Set(role.permissions.map((code) => code.split(".")[0] ?? code))];
  return codes.map((code) => productNames.value.get(code) ?? code.toUpperCase()).join(", ");
}

const isEditable = (role: RoleDto) => canManage.value && !role.isSystem;

// Create / edit / view -----------------------------------------------------------------
const formOpen = ref(false);
const editing = ref<RoleDto | null>(null);

function openRole(role: RoleDto | null): void {
  editing.value = role;
  formOpen.value = true;
}

function viewMembers(role: RoleDto): void {
  void router.push({ name: "users", query: { role: role.id } });
}

// Delete -----------------------------------------------------------------------------
const deleteRole = useDeleteRole();
const pendingDelete = ref<RoleDto | null>(null);
// Keep the role on screen while the dialog animates closed.
const shownDelete = ref<RoleDto | null>(null);

function requestDelete(role: RoleDto): void {
  pendingDelete.value = role;
  shownDelete.value = role;
}

const confirmOpen = computed({
  get: () => !!pendingDelete.value,
  set: (value) => {
    if (!value && !deleteRole.isPending.value) pendingDelete.value = null;
  },
});

const deleteDescription = computed(() => {
  const role = shownDelete.value;
  if (!role) return "";
  return role.userCount > 0
    ? `${pluralize(role.userCount, "person", "people")} still ${role.userCount === 1 ? "has" : "have"} this role. Give them another role first; a role can't be deleted while it's assigned.`
    : "Nobody has this role. This can't be undone.";
});

async function confirmDelete(): Promise<void> {
  const role = pendingDelete.value;
  if (!role) return;
  try {
    await deleteRole.mutateAsync(role.id);
    toast.success("Role deleted", { description: `${role.name} no longer exists.` });
    pendingDelete.value = null;
  } catch (err) {
    // 409 when people still have the role: show the server's explanation.
    toast.error(`Couldn't delete ${role.name}`, { description: getErrorMessage(err) });
    pendingDelete.value = null;
  }
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeader
      title="Roles"
      :description="`What people can see and do in ${session.workspace?.companyName ?? 'this workspace'}. A person can have several roles.`"
    >
      <template #actions>
        <Tooltip content="Refresh">
          <Button variant="outline" size="icon" aria-label="Refresh" @click="refetch()">
            <RefreshCw :class="isFetching && 'animate-spin'" />
          </Button>
        </Tooltip>
        <Button v-if="canManage" @click="openRole(null)"><ShieldPlus /> New role</Button>
      </template>
    </PageHeader>

    <Card class="overflow-hidden">
      <EmptyState
        v-if="isError && !roles"
        :icon="TriangleAlert"
        tone="destructive"
        title="Couldn't load roles"
        :description="getErrorMessage(error)"
      >
        <Button variant="outline" size="sm" @click="refetch()"><RefreshCw /> Try again</Button>
      </EmptyState>

      <Table v-else>
        <TableHeader>
          <TableRow class="hover:bg-transparent">
            <TableHead class="min-w-60">Role</TableHead>
            <TableHead>Permissions</TableHead>
            <TableHead class="hidden md:table-cell">People</TableHead>
            <TableHead class="hidden sm:table-cell">Type</TableHead>
            <TableHead class="w-12 text-right"><span class="sr-only">Actions</span></TableHead>
          </TableRow>
        </TableHeader>

        <TableBody>
          <template v-if="isPending">
            <TableRow v-for="i in 4" :key="`s-${i}`" class="hover:bg-transparent">
              <TableCell>
                <div class="flex items-center gap-3">
                  <Skeleton class="size-9 rounded-lg" />
                  <div class="grid gap-1.5">
                    <Skeleton class="h-3.5 w-32" />
                    <Skeleton class="h-3 w-44" />
                  </div>
                </div>
              </TableCell>
              <TableCell><Skeleton class="h-5 w-28 rounded-full" /></TableCell>
              <TableCell class="hidden md:table-cell"><Skeleton class="h-4 w-10" /></TableCell>
              <TableCell class="hidden sm:table-cell"
                ><Skeleton class="h-5 w-16 rounded-full"
              /></TableCell>
              <TableCell />
            </TableRow>
          </template>

          <TableRow v-else-if="!roles?.length" class="hover:bg-transparent">
            <TableCell :colspan="5" class="p-0">
              <EmptyState :icon="ShieldCheck" title="No roles yet" />
            </TableCell>
          </TableRow>

          <TableRow
            v-for="role in roles"
            v-else
            :key="role.id"
            class="group cursor-pointer"
            tabindex="0"
            :aria-label="`Open ${role.name}`"
            @click="openRole(role)"
            @keydown.enter.self="openRole(role)"
          >
            <TableCell class="min-w-60">
              <div class="flex items-center gap-3">
                <span
                  :class="
                    cn(
                      'flex size-9 shrink-0 items-center justify-center rounded-lg',
                      role.grantsAllPermissions
                        ? 'bg-primary/10 text-primary'
                        : 'bg-muted text-muted-foreground',
                    )
                  "
                >
                  <ShieldCheck v-if="role.grantsAllPermissions" class="size-4" />
                  <User v-else class="size-4" />
                </span>
                <div class="grid min-w-0 leading-tight">
                  <span class="truncate font-medium">{{ role.name }}</span>
                  <span class="truncate text-[13px] text-muted-foreground">{{
                    role.description || "No description"
                  }}</span>
                </div>
              </div>
            </TableCell>

            <TableCell>
              <div class="grid gap-0.5">
                <span class="text-sm">
                  {{
                    role.grantsAllPermissions
                      ? "All permissions"
                      : pluralize(role.permissions.length, "permission")
                  }}
                </span>
                <span
                  v-if="!role.grantsAllPermissions && role.permissions.length"
                  class="text-xs text-muted-foreground"
                  >{{ productsOf(role) }}</span
                >
              </div>
            </TableCell>

            <TableCell class="hidden md:table-cell">
              <button
                v-if="canSeeUsers && role.userCount > 0"
                type="button"
                class="inline-flex cursor-pointer items-center gap-1.5 rounded text-sm tabular hover:text-primary hover:underline"
                :aria-label="`View the ${pluralize(role.userCount, 'person', 'people')} with ${role.name}`"
                @click.stop="viewMembers(role)"
              >
                <Users class="size-3.5 text-muted-foreground" />{{ role.userCount }}
              </button>
              <span
                v-else
                class="inline-flex items-center gap-1.5 text-sm text-muted-foreground tabular"
              >
                <Users class="size-3.5" />{{ role.userCount }}
              </span>
            </TableCell>

            <TableCell class="hidden sm:table-cell">
              <Badge v-if="role.isSystem" variant="secondary"><Lock /> System</Badge>
              <Badge v-else variant="outline">Custom</Badge>
            </TableCell>

            <TableCell class="w-12 text-right">
              <div class="flex justify-end" @click.stop @keydown.stop>
                <DropdownMenu>
                  <DropdownMenuTrigger as-child>
                    <Button
                      variant="ghost"
                      size="icon-sm"
                      class="opacity-60 group-hover:opacity-100 data-[state=open]:opacity-100"
                      :aria-label="`Actions for ${role.name}`"
                    >
                      <Ellipsis />
                    </Button>
                  </DropdownMenuTrigger>
                  <DropdownMenuContent align="end" class="w-52">
                    <DropdownMenuItem v-if="isEditable(role)" @select="openRole(role)"
                      ><Pencil /> Edit role</DropdownMenuItem
                    >
                    <DropdownMenuItem v-else @select="openRole(role)"
                      ><Eye /> View permissions</DropdownMenuItem
                    >
                    <DropdownMenuItem
                      v-if="canSeeUsers"
                      :disabled="role.userCount === 0"
                      @select="viewMembers(role)"
                      ><Users /> View people</DropdownMenuItem
                    >
                    <template v-if="isEditable(role)">
                      <DropdownMenuSeparator />
                      <DropdownMenuItem variant="destructive" @select="requestDelete(role)">
                        <Trash2 /> Delete role
                      </DropdownMenuItem>
                    </template>
                  </DropdownMenuContent>
                </DropdownMenu>
              </div>
            </TableCell>
          </TableRow>
        </TableBody>
      </Table>
    </Card>

    <RoleFormDialog v-model:open="formOpen" :role="editing" />

    <ConfirmDialog
      v-model:open="confirmOpen"
      :title="`Delete ${shownDelete?.name ?? 'role'}?`"
      :description="deleteDescription"
      confirm-text="Delete role"
      tone="destructive"
      :loading="deleteRole.isPending.value"
      @confirm="confirmDelete"
    />
  </div>
</template>
