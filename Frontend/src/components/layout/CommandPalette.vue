<script setup lang="ts">
import {
  CornerDownLeft,
  KeyRound,
  LayoutDashboard,
  Link2,
  LoaderCircle,
  LogOut,
  Moon,
  Palette,
  Search,
  SearchX,
  Settings,
  ShieldCheck,
  UserPlus,
  Users,
} from "@lucide/vue";
import { keepPreviousData, useQuery } from "@tanstack/vue-query";
import { refDebounced, useEventListener } from "@vueuse/core";
import { computed, nextTick, ref, watch, type Component } from "vue";
import { useRouter } from "vue-router";

import {
  Avatar,
  Dialog,
  DialogContent,
  DialogDescription,
  DialogTitle,
  Kbd,
} from "@/components/ui";
import { useSessionActions } from "@/composables/useSessionActions";
import { useTheme } from "@/composables/useTheme";
import { userKeys } from "@/composables/useUsers";
import { usersApi } from "@/lib/api/services";
import { PERMISSIONS, type PlatformPermission } from "@/lib/permissions";
import { useSessionStore } from "@/stores/session";
import { useUiStore } from "@/stores/ui";
import { useUserActionsStore } from "@/stores/userActions";
import type { ListUsersParams, UserDto } from "@/types/api";

interface PaletteItem {
  key: string;
  group: "People" | "Navigate" | "Actions";
  label: string;
  hint?: string;
  keywords?: string;
  icon?: Component;
  user?: UserDto;
  /** Shown only with this permission in the current workspace. */
  permission?: PlatformPermission;
  run: () => unknown;
}

const ui = useUiStore();
const session = useSessionStore();
const actions = useUserActionsStore();
const router = useRouter();
const { toggle: toggleTheme } = useTheme();
const { copySignInLink, signOut } = useSessionActions();

const query = ref("");
const term = refDebounced(
  computed(() => query.value.trim()),
  200,
);
const active = ref(0);
const inputRef = ref<HTMLInputElement | null>(null);

// People search (shares the users list cache); needs permission to read users.
const canSearchPeople = computed(() => session.can(PERMISSIONS.usersRead));
const searchParams = computed<ListUsersParams>(() => ({
  pageNumber: 1,
  pageSize: 6,
  search: term.value,
}));
const people = useQuery({
  queryKey: computed(() => userKeys.list(searchParams.value)),
  queryFn: () => usersApi.list(searchParams.value),
  enabled: computed(() => ui.commandOpen && canSearchPeople.value && term.value.length >= 2),
  placeholderData: keepPreviousData,
  staleTime: 15_000,
});

// Only pages and actions the person may use in this workspace.
const commands = computed(() => {
  const items: PaletteItem[] = [
    {
      key: "nav-overview",
      group: "Navigate",
      label: "Overview",
      keywords: "dashboard home stats",
      icon: LayoutDashboard,
      run: () => router.push({ name: "dashboard" }),
    },
    {
      key: "nav-users",
      group: "Navigate",
      label: "Users",
      keywords: "team members people directory",
      icon: Users,
      permission: PERMISSIONS.usersRead,
      run: () => router.push({ name: "users" }),
    },
    {
      key: "nav-roles",
      group: "Navigate",
      label: "Roles",
      keywords: "permissions access administrator member",
      icon: ShieldCheck,
      permission: PERMISSIONS.rolesRead,
      run: () => router.push({ name: "roles" }),
    },
    {
      key: "nav-settings",
      group: "Navigate",
      label: "Account settings",
      keywords: "profile me",
      icon: Settings,
      run: () => router.push({ name: "settings", params: { tab: "profile" } }),
    },
    {
      key: "nav-security",
      group: "Navigate",
      label: "Change password",
      keywords: "security password",
      icon: KeyRound,
      run: () => router.push({ name: "settings", params: { tab: "security" } }),
    },
    {
      key: "act-invite",
      group: "Actions",
      label: "Invite a user",
      keywords: "add new create member",
      icon: UserPlus,
      permission: PERMISSIONS.usersManage,
      run: () => actions.invite(),
    },
    {
      key: "act-branding",
      group: "Actions",
      label: "Customize company branding",
      keywords: "logo theme colour color brand company appearance",
      icon: Palette,
      permission: PERMISSIONS.brandingManage,
      run: () => router.push({ name: "company" }),
    },
    {
      key: "act-theme",
      group: "Actions",
      label: "Toggle dark mode",
      keywords: "theme light appearance",
      icon: Moon,
      run: toggleTheme,
    },
    {
      key: "act-link",
      group: "Actions",
      label: "Copy sign-in link",
      keywords: "share url workspace",
      icon: Link2,
      run: copySignInLink,
    },
    {
      key: "act-signout",
      group: "Actions",
      label: "Sign out",
      keywords: "log out logout exit",
      icon: LogOut,
      run: signOut,
    },
  ];
  return items.filter((item) => !item.permission || session.can(item.permission));
});

const items = computed<PaletteItem[]>(() => {
  const q = query.value.trim().toLowerCase();
  const matchingCommands = q
    ? commands.value.filter((c) => `${c.label} ${c.keywords ?? ""}`.toLowerCase().includes(q))
    : commands.value;
  const matchingPeople =
    canSearchPeople.value && term.value.length >= 2
      ? (people.data.value?.items ?? []).map<PaletteItem>((user) => ({
          key: `user-${user.id}`,
          group: "People",
          label: user.fullName,
          hint: user.email,
          user,
          run: () => ui.openUser(user.id),
        }))
      : [];
  return [...matchingPeople, ...matchingCommands];
});

const groups = computed(() => {
  const order: PaletteItem["group"][] = ["People", "Navigate", "Actions"];
  return order
    .map((name) => ({
      name,
      entries: items.value
        .map((item, index) => ({ item, index }))
        .filter((entry) => entry.item.group === name),
    }))
    .filter((group) => group.entries.length);
});

watch(query, () => (active.value = 0));
watch(items, (list) => {
  if (active.value >= list.length) active.value = Math.max(list.length - 1, 0);
});
watch(active, async (index) => {
  await nextTick();
  document.getElementById(`cmd-${items.value[index]?.key}`)?.scrollIntoView({ block: "nearest" });
});
watch(
  () => ui.commandOpen,
  (open) => {
    if (!open) query.value = "";
  },
);

function select(item: PaletteItem | undefined): void {
  if (!item) return;
  ui.commandOpen = false;
  // Run after the dialog closes so focus returns to the page first.
  setTimeout(() => item.run(), 0);
}

function onKeydown(event: KeyboardEvent): void {
  const count = items.value.length;
  if (event.key === "ArrowDown" && count) {
    event.preventDefault();
    active.value = (active.value + 1) % count;
  } else if (event.key === "ArrowUp" && count) {
    event.preventDefault();
    active.value = (active.value - 1 + count) % count;
  } else if (event.key === "Enter") {
    event.preventDefault();
    select(items.value[active.value]);
  }
}

// ⌘K / Ctrl+K anywhere, or "/" when not typing in a field.
useEventListener(window, "keydown", (event: KeyboardEvent) => {
  if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === "k") {
    event.preventDefault();
    ui.commandOpen = !ui.commandOpen;
    return;
  }
  const target = event.target as HTMLElement | null;
  const typing = target?.closest("input, textarea, select, [contenteditable='true']");
  if (event.key === "/" && !typing && !ui.commandOpen) {
    event.preventDefault();
    ui.commandOpen = true;
  }
});
</script>

<template>
  <Dialog v-model:open="ui.commandOpen">
    <DialogContent
      hide-close
      class="top-[12vh] translate-y-0 gap-0 overflow-hidden p-0 sm:max-w-xl"
      @open-auto-focus.prevent="inputRef?.focus()"
    >
      <DialogTitle class="sr-only">Command palette</DialogTitle>
      <DialogDescription class="sr-only"
        >Search people, jump to a page or run an action.</DialogDescription
      >

      <div class="flex items-center gap-3 border-b px-4">
        <Search class="size-4 shrink-0 text-muted-foreground" />
        <input
          ref="inputRef"
          v-model="query"
          class="h-13 min-w-0 flex-1 bg-transparent text-[15px] outline-none placeholder:text-muted-foreground"
          placeholder="Search people, pages and actions…"
          role="combobox"
          aria-expanded="true"
          aria-controls="command-list"
          aria-autocomplete="list"
          :aria-activedescendant="items[active] ? `cmd-${items[active]!.key}` : undefined"
          autocomplete="off"
          spellcheck="false"
          @keydown="onKeydown"
        />
        <LoaderCircle
          v-if="people.isFetching.value"
          class="size-4 animate-spin text-muted-foreground"
        />
        <Kbd>Esc</Kbd>
      </div>

      <div id="command-list" role="listbox" class="max-h-[min(60vh,420px)] overflow-y-auto p-2">
        <div
          v-for="group in groups"
          :key="group.name"
          role="group"
          :aria-label="group.name"
          class="mb-1 last:mb-0"
        >
          <p
            class="px-2.5 pt-2 pb-1.5 text-[11px] font-medium tracking-wider text-muted-foreground uppercase"
          >
            {{ group.name }}
          </p>
          <div
            v-for="{ item, index } in group.entries"
            :id="`cmd-${item.key}`"
            :key="item.key"
            role="option"
            :aria-selected="index === active"
            :data-active="index === active || undefined"
            class="flex cursor-pointer items-center gap-3 rounded-lg px-2.5 py-2 text-sm data-active:bg-accent data-active:text-accent-foreground"
            @mousemove="active = index"
            @click="select(item)"
          >
            <Avatar v-if="item.user" :name="item.user.fullName" :seed="item.user.email" size="xs" />
            <span
              v-else
              class="flex size-6 items-center justify-center rounded-md border bg-card text-muted-foreground"
            >
              <component :is="item.icon" class="size-3.5" />
            </span>
            <span class="min-w-0 flex-1 truncate">
              {{ item.label }}
              <span v-if="item.hint" class="ml-1.5 text-muted-foreground">{{ item.hint }}</span>
            </span>
            <CornerDownLeft v-if="index === active" class="size-3.5 text-muted-foreground" />
          </div>
        </div>

        <div v-if="!items.length" class="flex flex-col items-center gap-2 px-6 py-12 text-center">
          <SearchX class="size-5 text-muted-foreground" />
          <p class="text-sm font-medium">No results for “{{ query.trim() }}”</p>
          <p class="text-xs text-muted-foreground">Try a name, an email address or a page.</p>
        </div>
      </div>

      <div
        class="flex items-center gap-4 border-t bg-muted/40 px-4 py-2.5 text-xs text-muted-foreground"
      >
        <span class="flex items-center gap-1.5"><Kbd>↑</Kbd><Kbd>↓</Kbd> navigate</span>
        <span class="flex items-center gap-1.5"><Kbd>↵</Kbd> select</span>
        <span class="ml-auto hidden sm:inline">Type 2+ letters to search people</span>
      </div>
    </DialogContent>
  </Dialog>
</template>
