<script setup lang="ts">
import {
  CalendarPlus,
  Copy,
  Ellipsis,
  History,
  KeyRound,
  LogIn,
  MailCheck,
  Pencil,
  RefreshCw,
  SearchX,
  ShieldCheck,
  Trash2,
  UserCheck,
  UserX,
} from "@lucide/vue";
import { useClipboard } from "@vueuse/core";
import { computed } from "vue";
import { toast } from "vue-sonner";

import EmptyState from "@/components/shared/EmptyState.vue";
import {
  Avatar,
  Button,
  DialogDescription,
  DialogTitle,
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
  Separator,
  Sheet,
  SheetContent,
  Skeleton,
  Tooltip,
} from "@/components/ui";
import { useUserQuery } from "@/composables/useUsers";
import { getErrorMessage } from "@/lib/api/errors";
import { formatDateTime, fromNow } from "@/lib/format";
import { PERMISSIONS } from "@/lib/permissions";
import { useSessionStore } from "@/stores/session";
import { useUiStore } from "@/stores/ui";
import { useUserActionsStore } from "@/stores/userActions";

import RoleBadges from "./RoleBadges.vue";
import StatusBadge from "./StatusBadge.vue";

const ui = useUiStore();
const session = useSessionStore();
const actions = useUserActionsStore();

const {
  data: user,
  isPending,
  isError,
  error,
  refetch,
  isFetching,
} = useUserQuery(() => ui.activeUserId);

const open = computed({
  get: () => !!ui.activeUserId,
  set: (value) => {
    if (!value) ui.closeUser();
  },
});

const isSelf = computed(() => user.value?.id === session.userId);
const canManage = computed(() => session.can(PERMISSIONS.usersManage));

const { copy } = useClipboard({ legacy: true });
async function copyEmail(): Promise<void> {
  if (!user.value) return;
  await copy(user.value.email);
  toast.success("Email copied");
}

// Focus the sheet itself, not its first button (which would pop that button's tooltip).
function focusSheet(event: Event): void {
  event.preventDefault();
  (event.target as HTMLElement | null)?.focus();
}

const timeline = computed(() => {
  const u = user.value;
  if (!u) return [];
  return [
    { icon: LogIn, label: "Last sign-in", value: u.lastLoginAt, empty: "Hasn't signed in yet" },
    {
      icon: KeyRound,
      label: "Password changed",
      value: u.passwordChangedAt,
      empty: "No password set yet",
    },
    { icon: History, label: "Profile updated", value: u.updatedAt, empty: "Never updated" },
    { icon: CalendarPlus, label: "Joined", value: u.createdAt, empty: "—" },
  ];
});
</script>

<template>
  <Sheet v-model:open="open">
    <SheetContent class="gap-0 sm:max-w-lg" @open-auto-focus="focusSheet">
      <!-- Loading -->
      <div v-if="isPending" class="grid gap-6 p-6">
        <div class="flex items-center gap-4">
          <Skeleton class="size-16 rounded-full" />
          <div class="grid flex-1 gap-2">
            <Skeleton class="h-5 w-40" />
            <Skeleton class="h-4 w-56" />
          </div>
        </div>
        <Skeleton v-for="i in 4" :key="i" class="h-12 w-full" />
        <DialogTitle class="sr-only">Loading user</DialogTitle>
        <DialogDescription class="sr-only">Loading user details</DialogDescription>
      </div>

      <!-- Error -->
      <div v-else-if="isError || !user" class="flex flex-1 items-center justify-center">
        <DialogTitle class="sr-only">User unavailable</DialogTitle>
        <DialogDescription class="sr-only">{{ getErrorMessage(error) }}</DialogDescription>
        <EmptyState
          :icon="SearchX"
          tone="destructive"
          title="Couldn't load this user"
          :description="getErrorMessage(error, 'They may have been removed.')"
        >
          <Button variant="outline" size="sm" @click="refetch()"> <RefreshCw /> Try again </Button>
        </EmptyState>
      </div>

      <template v-else>
        <!-- Header -->
        <div class="relative overflow-hidden border-b">
          <div
            class="absolute inset-x-0 top-0 h-20 bg-gradient-to-br from-primary/15 via-primary/5 to-transparent"
            aria-hidden="true"
          />
          <div class="relative grid gap-4 px-6 pt-10 pb-5">
            <Avatar
              :name="user.fullName"
              :seed="user.email"
              size="xl"
              class="ring-4 ring-background"
            />
            <div class="grid gap-1">
              <DialogTitle class="flex items-center gap-2 text-xl font-semibold tracking-tight">
                {{ user.fullName }}
                <span v-if="isSelf" class="text-sm font-normal text-muted-foreground">(you)</span>
                <RefreshCw v-if="isFetching" class="size-3.5 animate-spin text-muted-foreground" />
              </DialogTitle>
              <DialogDescription class="flex items-center gap-1.5 text-sm text-muted-foreground">
                {{ user.email }}
                <Tooltip content="Copy email">
                  <button
                    type="button"
                    class="cursor-pointer rounded p-1 hover:bg-accent hover:text-foreground"
                    aria-label="Copy email"
                    @click="copyEmail"
                  >
                    <Copy class="size-3.5" />
                  </button>
                </Tooltip>
              </DialogDescription>
            </div>
            <div class="flex flex-wrap items-center gap-1.5">
              <RoleBadges :roles="user.roles" />
              <StatusBadge :user="user" />
            </div>

            <div v-if="canManage" class="flex flex-wrap gap-2 pt-1">
              <Button size="sm" @click="actions.edit(user)"><Pencil /> Edit</Button>
              <Button
                v-if="user.mustChangePassword"
                size="sm"
                variant="outline"
                @click="actions.request('resend', user)"
              >
                <MailCheck /> Resend invite
              </Button>
              <DropdownMenu v-if="!isSelf">
                <DropdownMenuTrigger as-child>
                  <Button size="icon-sm" variant="outline" aria-label="More actions">
                    <Ellipsis />
                  </Button>
                </DropdownMenuTrigger>
                <DropdownMenuContent align="start">
                  <DropdownMenuItem
                    v-if="user.isActive"
                    @select="actions.request('deactivate', user)"
                  >
                    <UserX /> Deactivate
                  </DropdownMenuItem>
                  <DropdownMenuItem v-else @select="actions.request('activate', user)">
                    <UserCheck /> Reactivate
                  </DropdownMenuItem>
                  <DropdownMenuSeparator />
                  <DropdownMenuItem variant="destructive" @select="actions.request('delete', user)">
                    <Trash2 /> Remove from workspace
                  </DropdownMenuItem>
                </DropdownMenuContent>
              </DropdownMenu>
            </div>
          </div>
        </div>

        <div class="grid flex-1 content-start gap-7 overflow-y-auto px-6 py-6">
          <!-- Access -->
          <section class="grid gap-3">
            <h3 class="text-xs font-medium tracking-wide text-muted-foreground uppercase">
              Access
            </h3>
            <dl class="grid gap-px overflow-hidden rounded-lg border bg-border">
              <div class="flex items-center justify-between gap-4 bg-card px-4 py-3">
                <dt class="flex items-center gap-2.5 text-sm text-muted-foreground">
                  <ShieldCheck class="size-4" /> Roles
                </dt>
                <dd class="text-right text-sm font-medium">
                  {{ user.roles.map((r) => r.name).join(", ") || "No role" }}
                </dd>
              </div>
              <div class="flex items-center justify-between gap-4 bg-card px-4 py-3">
                <dt class="flex items-center gap-2.5 text-sm text-muted-foreground">
                  <UserCheck class="size-4" /> Sign-in
                </dt>
                <dd class="text-right text-sm font-medium">
                  {{ user.isActive ? "Allowed" : "Blocked (inactive)" }}
                </dd>
              </div>
              <div class="flex items-center justify-between gap-4 bg-card px-4 py-3">
                <dt class="flex items-center gap-2.5 text-sm text-muted-foreground">
                  <KeyRound class="size-4" /> Password
                </dt>
                <dd class="text-right text-sm font-medium">
                  {{ user.mustChangePassword ? "Awaiting first sign-in" : "Set by user" }}
                </dd>
              </div>
            </dl>
          </section>

          <Separator />

          <!-- Activity -->
          <section class="grid gap-3">
            <h3 class="text-xs font-medium tracking-wide text-muted-foreground uppercase">
              Activity
            </h3>
            <ol class="relative grid gap-5 pl-1">
              <span class="absolute top-2 bottom-2 left-[17px] w-px bg-border" aria-hidden="true" />
              <li
                v-for="item in timeline"
                :key="item.label"
                class="relative flex items-start gap-3.5"
              >
                <span
                  class="relative flex size-8 shrink-0 items-center justify-center rounded-full border bg-card text-muted-foreground"
                >
                  <component :is="item.icon" class="size-3.5" />
                </span>
                <div class="grid gap-0.5 pt-1">
                  <span class="text-sm font-medium">{{ item.label }}</span>
                  <span v-if="item.value" class="text-xs text-muted-foreground">
                    {{ fromNow(item.value) }} · {{ formatDateTime(item.value) }}
                  </span>
                  <span v-else class="text-xs text-muted-foreground">{{ item.empty }}</span>
                </div>
              </li>
            </ol>
          </section>
        </div>
      </template>
    </SheetContent>
  </Sheet>
</template>
