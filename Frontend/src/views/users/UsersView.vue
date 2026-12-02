<script setup lang="ts">
import {
  Check,
  ChevronLeft,
  ChevronRight,
  ChevronsLeft,
  ChevronsRight,
  Copy,
  Download,
  Ellipsis,
  Eye,
  MailCheck,
  Pencil,
  RefreshCw,
  Search,
  SearchX,
  SlidersHorizontal,
  Trash2,
  TriangleAlert,
  UserCheck,
  UserPlus,
  Users,
  UserX,
  X,
} from "@lucide/vue";
import {
  createColumnHelper,
  getCoreRowModel,
  useVueTable,
  type VisibilityState,
} from "@tanstack/vue-table";
import { refDebounced, useClipboard, useLocalStorage } from "@vueuse/core";
import { computed, ref, watch } from "vue";
import { useRoute, useRouter } from "vue-router";
import { toast } from "vue-sonner";

import EmptyState from "@/components/shared/EmptyState.vue";
import PageHeader from "@/components/shared/PageHeader.vue";
import {
  Avatar,
  Badge,
  Button,
  Card,
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
  Input,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  Skeleton,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  Tooltip,
} from "@/components/ui";
import RoleBadges from "@/components/users/RoleBadges.vue";
import StatusBadge from "@/components/users/StatusBadge.vue";
import { useRolesQuery } from "@/composables/useRoles";
import { useUserExport } from "@/composables/useUserExport";
import { useUsersQuery } from "@/composables/useUsers";
import { getErrorMessage } from "@/lib/api/errors";
import { formatDate, formatDateTime, fromNow } from "@/lib/format";
import { PERMISSIONS } from "@/lib/permissions";
import { cn, compact, pluralize } from "@/lib/utils";
import { useSessionStore } from "@/stores/session";
import { useUiStore } from "@/stores/ui";
import { useUserActionsStore } from "@/stores/userActions";
import type { ListUsersParams, UserDto } from "@/types/api";

/** "all" or a role id. */
type RoleFilter = string;
type StatusFilter = "all" | "active" | "inactive";

const route = useRoute();
const router = useRouter();
const session = useSessionStore();
const ui = useUiStore();
const actions = useUserActionsStore();
const { exporting, exportCsv } = useUserExport();
const { copy } = useClipboard({ legacy: true });

const canManage = computed(() => session.can(PERMISSIONS.usersManage));
// The role filter lists the company's roles, which needs permission to read roles.
const canFilterByRole = computed(() => session.can(PERMISSIONS.rolesRead));
const { data: roles } = useRolesQuery(canFilterByRole);

// Filters live in the URL so a filtered view can be bookmarked or shared.
const q = (key: string) =>
  typeof route.query[key] === "string" ? (route.query[key] as string) : "";
const PAGE_SIZES = [10, 25, 50, 100] as const;

const search = ref(q("q"));
const role = ref<RoleFilter>(q("role") || "all");
const status = ref<StatusFilter>(
  ["active", "inactive"].includes(q("status")) ? (q("status") as StatusFilter) : "all",
);
const page = ref(Math.max(1, Number(q("page")) || 1));
const pageSize = ref<number>(PAGE_SIZES.includes(Number(q("size")) as 10) ? Number(q("size")) : 10);

const debouncedSearch = refDebounced(search, 300);

const filters = computed<Omit<ListUsersParams, "pageNumber" | "pageSize">>(() => ({
  search: debouncedSearch.value.trim() || null,
  roleId: role.value === "all" ? null : role.value,
  isActive: status.value === "all" ? null : status.value === "active",
}));
const params = computed<ListUsersParams>(() => ({
  pageNumber: page.value,
  pageSize: pageSize.value,
  ...filters.value,
}));
const hasFilters = computed(
  () => !!(search.value.trim() || role.value !== "all" || status.value !== "all"),
);

watch([debouncedSearch, role, status, pageSize], () => (page.value = 1));
watch(params, () => {
  void router.replace({
    query: compact({
      q: debouncedSearch.value.trim(),
      role: role.value === "all" ? undefined : role.value,
      status: status.value === "all" ? undefined : status.value,
      page: page.value > 1 ? String(page.value) : undefined,
      size: pageSize.value !== 10 ? String(pageSize.value) : undefined,
    }),
  });
});

function resetFilters(): void {
  search.value = "";
  role.value = "all";
  status.value = "all";
}

const { data, isPending, isFetching, isError, error, refetch, isPlaceholderData } =
  useUsersQuery(params);

// Pages can shrink after deletes; step back instead of showing an empty page.
watch(data, (result) => {
  if (
    result &&
    result.items.length === 0 &&
    result.totalPages > 0 &&
    page.value > result.totalPages
  ) {
    page.value = result.totalPages;
  }
});

// Table model (TanStack Table): column definitions + persisted column visibility.
const columnHelper = createColumnHelper<UserDto>();
const columns = [
  columnHelper.accessor("fullName", { id: "user", header: "User", enableHiding: false }),
  columnHelper.accessor("roles", { id: "roles", header: "Roles" }),
  columnHelper.accessor("isActive", { id: "status", header: "Status" }),
  columnHelper.accessor("lastLoginAt", { id: "lastLoginAt", header: "Last active" }),
  columnHelper.accessor("createdAt", { id: "createdAt", header: "Added" }),
  columnHelper.display({ id: "actions", header: "", enableHiding: false }),
];
const responsive: Record<string, string> = {
  // Keep names readable on narrow screens; the table scrolls sideways instead.
  user: "min-w-60",
  lastLoginAt: "hidden md:table-cell",
  createdAt: "hidden lg:table-cell",
  actions: "w-12 text-right",
};

const columnVisibility = useLocalStorage<VisibilityState>("um.users.columns", {});
const table = useVueTable({
  get data() {
    return data.value?.items ?? [];
  },
  columns,
  getRowId: (row) => row.id,
  getCoreRowModel: getCoreRowModel(),
  manualPagination: true,
  get rowCount() {
    return data.value?.totalCount ?? 0;
  },
  state: {
    get columnVisibility() {
      return columnVisibility.value;
    },
  },
  onColumnVisibilityChange: (updater) => {
    columnVisibility.value =
      typeof updater === "function" ? updater(columnVisibility.value) : updater;
  },
});

const totalPages = computed(() => Math.max(1, data.value?.totalPages ?? 1));
const skeletonRows = computed(() => Math.min(pageSize.value, 8));

function open(user: UserDto): void {
  ui.openUser(user.id);
}

async function copyEmail(user: UserDto): Promise<void> {
  await copy(user.email);
  toast.success("Email copied", { description: user.email });
}

function onExport(): void {
  void exportCsv(filters.value, session.workspace?.companyName ?? "workspace");
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeader
      title="Users"
      :description="
        data
          ? `${pluralize(data.totalCount, hasFilters ? 'match' : 'person', hasFilters ? 'matches' : 'people')} in ${session.workspace?.companyName}`
          : 'Everyone with access to your workspace.'
      "
    >
      <template #actions>
        <Button
          variant="outline"
          :loading="exporting"
          :disabled="!data?.totalCount"
          @click="onExport"
        >
          <Download v-if="!exporting" /> Export
        </Button>
        <Button v-if="canManage" @click="actions.invite()"><UserPlus /> Invite user</Button>
      </template>
    </PageHeader>

    <Card class="overflow-hidden">
      <!-- Toolbar -->
      <div class="flex flex-col gap-3 border-b p-4 lg:flex-row lg:items-center">
        <div class="relative w-full lg:max-w-xs">
          <Search
            class="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground"
          />
          <Input
            v-model="search"
            placeholder="Search name or email…"
            class="pr-9 pl-9"
            aria-label="Search users"
          />
          <button
            v-if="search"
            type="button"
            class="absolute top-1/2 right-2 flex size-6 -translate-y-1/2 cursor-pointer items-center justify-center rounded text-muted-foreground hover:bg-accent hover:text-foreground"
            aria-label="Clear search"
            @click="search = ''"
          >
            <X class="size-3.5" />
          </button>
        </div>

        <div class="flex flex-1 flex-wrap items-center gap-2">
          <Select v-if="canFilterByRole" v-model="role">
            <SelectTrigger class="w-[160px]" aria-label="Filter by role"
              ><SelectValue placeholder="All roles"
            /></SelectTrigger>
            <SelectContent>
              <SelectItem value="all">All roles</SelectItem>
              <SelectItem v-for="option in roles" :key="option.id" :value="option.id">{{
                option.name
              }}</SelectItem>
            </SelectContent>
          </Select>
          <Select v-model="status">
            <SelectTrigger class="w-[140px]" aria-label="Filter by status"
              ><SelectValue
            /></SelectTrigger>
            <SelectContent>
              <SelectItem value="all">All statuses</SelectItem>
              <SelectItem value="active">Active</SelectItem>
              <SelectItem value="inactive">Inactive</SelectItem>
            </SelectContent>
          </Select>
          <Button v-if="hasFilters" variant="ghost" size="sm" @click="resetFilters">
            Reset <X />
          </Button>
        </div>

        <div class="flex items-center gap-2">
          <Tooltip content="Refresh">
            <Button variant="outline" size="icon" aria-label="Refresh" @click="refetch()">
              <RefreshCw :class="isFetching && 'animate-spin'" />
            </Button>
          </Tooltip>
          <DropdownMenu>
            <DropdownMenuTrigger as-child>
              <Button variant="outline"><SlidersHorizontal /> Columns</Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="end" class="min-w-44">
              <DropdownMenuLabel>Visible columns</DropdownMenuLabel>
              <DropdownMenuItem
                v-for="column in table.getAllLeafColumns().filter((c) => c.getCanHide())"
                :key="column.id"
                @select="
                  (event: Event) => {
                    event.preventDefault();
                    column.toggleVisibility();
                  }
                "
              >
                <Check :class="cn('text-primary', !column.getIsVisible() && 'invisible')" />
                {{ column.columnDef.header }}
              </DropdownMenuItem>
            </DropdownMenuContent>
          </DropdownMenu>
        </div>
      </div>

      <!-- Error -->
      <EmptyState
        v-if="isError && !data"
        :icon="TriangleAlert"
        tone="destructive"
        title="Couldn't load users"
        :description="getErrorMessage(error)"
      >
        <Button variant="outline" size="sm" @click="refetch()"><RefreshCw /> Try again</Button>
      </EmptyState>

      <!-- Table -->
      <Table v-else :class="cn('transition-opacity', isPlaceholderData && 'opacity-60')">
        <TableHeader>
          <TableRow
            v-for="group in table.getHeaderGroups()"
            :key="group.id"
            class="hover:bg-transparent"
          >
            <TableHead
              v-for="header in group.headers"
              :key="header.id"
              :class="responsive[header.column.id]"
            >
              <span v-if="header.column.id === 'actions'" class="sr-only">Actions</span>
              <template v-else>{{ header.column.columnDef.header }}</template>
            </TableHead>
          </TableRow>
        </TableHeader>

        <TableBody>
          <!-- First load -->
          <template v-if="isPending">
            <TableRow v-for="i in skeletonRows" :key="`s-${i}`" class="hover:bg-transparent">
              <TableCell
                v-for="column in table.getVisibleLeafColumns()"
                :key="column.id"
                :class="responsive[column.id]"
              >
                <div v-if="column.id === 'user'" class="flex items-center gap-3">
                  <Skeleton class="size-9 rounded-full" />
                  <div class="grid gap-1.5">
                    <Skeleton class="h-3.5 w-32" />
                    <Skeleton class="h-3 w-44" />
                  </div>
                </div>
                <Skeleton v-else-if="column.id !== 'actions'" class="h-5 w-20 rounded-full" />
              </TableCell>
            </TableRow>
          </template>

          <!-- Empty -->
          <TableRow v-else-if="!table.getRowModel().rows.length" class="hover:bg-transparent">
            <TableCell :colspan="table.getVisibleLeafColumns().length" class="p-0">
              <EmptyState
                v-if="hasFilters"
                :icon="SearchX"
                title="No users match your filters"
                description="Try a different name, email or filter."
              >
                <Button variant="outline" size="sm" @click="resetFilters">Clear filters</Button>
              </EmptyState>
              <EmptyState
                v-else
                :icon="Users"
                title="No users yet"
                description="Invite your teammates to give them access to the workspace."
              >
                <Button v-if="canManage" size="sm" @click="actions.invite()"
                  ><UserPlus /> Invite user</Button
                >
              </EmptyState>
            </TableCell>
          </TableRow>

          <!-- Rows -->
          <TableRow
            v-for="row in table.getRowModel().rows"
            v-else
            :key="row.id"
            class="group cursor-pointer"
            tabindex="0"
            :aria-label="`Open ${row.original.fullName}`"
            @click="open(row.original)"
            @keydown.enter.self="open(row.original)"
          >
            <TableCell
              v-for="cell in row.getVisibleCells()"
              :key="cell.id"
              :class="responsive[cell.column.id]"
            >
              <template v-if="cell.column.id === 'user'">
                <div class="flex items-center gap-3">
                  <Avatar :name="row.original.fullName" :seed="row.original.email" />
                  <div class="grid min-w-0 leading-tight">
                    <span class="flex items-center gap-2 truncate font-medium">
                      {{ row.original.fullName }}
                      <Badge
                        v-if="row.original.id === session.userId"
                        variant="outline"
                        class="px-1.5 py-0 text-[10px]"
                        >You</Badge
                      >
                    </span>
                    <span class="truncate text-[13px] text-muted-foreground">{{
                      row.original.email
                    }}</span>
                  </div>
                </div>
              </template>

              <RoleBadges
                v-else-if="cell.column.id === 'roles'"
                :roles="row.original.roles"
                :max="2"
              />
              <StatusBadge v-else-if="cell.column.id === 'status'" :user="row.original" />

              <Tooltip
                v-else-if="cell.column.id === 'lastLoginAt'"
                :content="
                  row.original.lastLoginAt
                    ? formatDateTime(row.original.lastLoginAt)
                    : 'Has not signed in yet'
                "
              >
                <span class="text-muted-foreground">{{ fromNow(row.original.lastLoginAt) }}</span>
              </Tooltip>

              <span v-else-if="cell.column.id === 'createdAt'" class="text-muted-foreground">
                {{ formatDate(row.original.createdAt) }}
              </span>

              <div
                v-else-if="cell.column.id === 'actions'"
                class="flex justify-end"
                @click.stop
                @keydown.stop
              >
                <DropdownMenu>
                  <DropdownMenuTrigger as-child>
                    <Button
                      variant="ghost"
                      size="icon-sm"
                      class="opacity-60 group-hover:opacity-100 data-[state=open]:opacity-100"
                      :aria-label="`Actions for ${row.original.fullName}`"
                    >
                      <Ellipsis />
                    </Button>
                  </DropdownMenuTrigger>
                  <DropdownMenuContent align="end" class="w-52">
                    <DropdownMenuItem @select="open(row.original)"
                      ><Eye /> View details</DropdownMenuItem
                    >
                    <DropdownMenuItem @select="copyEmail(row.original)"
                      ><Copy /> Copy email</DropdownMenuItem
                    >
                    <template v-if="canManage">
                      <DropdownMenuSeparator />
                      <DropdownMenuItem @select="actions.edit(row.original)"
                        ><Pencil /> Edit user</DropdownMenuItem
                      >
                      <DropdownMenuItem
                        v-if="row.original.mustChangePassword"
                        @select="actions.request('resend', row.original)"
                      >
                        <MailCheck /> Resend invite
                      </DropdownMenuItem>
                      <template v-if="row.original.id !== session.userId">
                        <DropdownMenuItem
                          v-if="row.original.isActive"
                          @select="actions.request('deactivate', row.original)"
                        >
                          <UserX /> Deactivate
                        </DropdownMenuItem>
                        <DropdownMenuItem
                          v-else
                          @select="actions.request('activate', row.original)"
                        >
                          <UserCheck /> Reactivate
                        </DropdownMenuItem>
                        <DropdownMenuSeparator />
                        <DropdownMenuItem
                          variant="destructive"
                          @select="actions.request('delete', row.original)"
                        >
                          <Trash2 /> Remove from workspace
                        </DropdownMenuItem>
                      </template>
                    </template>
                  </DropdownMenuContent>
                </DropdownMenu>
              </div>
            </TableCell>
          </TableRow>
        </TableBody>
      </Table>

      <!-- Pagination -->
      <div
        v-if="data && data.totalCount > 0"
        class="flex flex-col gap-3 border-t px-4 py-3 text-sm sm:flex-row sm:items-center sm:justify-between"
      >
        <p class="text-muted-foreground">
          Showing
          <span class="font-medium text-foreground tabular">{{ data.from }}–{{ data.to }}</span> of
          <span class="font-medium text-foreground tabular">{{
            data.totalCount.toLocaleString()
          }}</span>
        </p>
        <div class="flex flex-wrap items-center gap-x-5 gap-y-2">
          <div class="flex items-center gap-2">
            <span class="text-muted-foreground">Rows</span>
            <Select
              :model-value="String(pageSize)"
              @update:model-value="(v) => (pageSize = Number(v))"
            >
              <SelectTrigger class="h-8 w-[72px]" aria-label="Rows per page"
                ><SelectValue
              /></SelectTrigger>
              <SelectContent>
                <SelectItem v-for="size in PAGE_SIZES" :key="size" :value="String(size)">{{
                  size
                }}</SelectItem>
              </SelectContent>
            </Select>
          </div>
          <span class="text-muted-foreground tabular">Page {{ page }} of {{ totalPages }}</span>
          <div class="flex items-center gap-1">
            <Button
              variant="outline"
              size="icon-sm"
              :disabled="page <= 1"
              aria-label="First page"
              @click="page = 1"
              ><ChevronsLeft
            /></Button>
            <Button
              variant="outline"
              size="icon-sm"
              :disabled="page <= 1"
              aria-label="Previous page"
              @click="page--"
              ><ChevronLeft
            /></Button>
            <Button
              variant="outline"
              size="icon-sm"
              :disabled="page >= totalPages"
              aria-label="Next page"
              @click="page++"
              ><ChevronRight
            /></Button>
            <Button
              variant="outline"
              size="icon-sm"
              :disabled="page >= totalPages"
              aria-label="Last page"
              @click="page = totalPages"
              ><ChevronsRight
            /></Button>
          </div>
        </div>
      </div>
    </Card>
  </div>
</template>
