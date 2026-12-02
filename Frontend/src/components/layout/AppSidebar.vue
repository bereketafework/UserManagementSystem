<script setup lang="ts">
import {
  LayoutDashboard,
  PanelLeft,
  Palette,
  Settings,
  ShieldCheck,
  UserPlus,
  Users,
} from "@lucide/vue";
import { computed, type Component } from "vue";
import { useRoute } from "vue-router";

import CompanyMark from "@/components/shared/CompanyMark.vue";
import { Tooltip } from "@/components/ui";
import { useUserStatsQuery } from "@/composables/useUsers";
import { PERMISSIONS, type PlatformPermission } from "@/lib/permissions";
import { cn } from "@/lib/utils";
import { useBrandingStore } from "@/stores/branding";
import { useSessionStore } from "@/stores/session";
import { useUiStore } from "@/stores/ui";
import { useUserActionsStore } from "@/stores/userActions";

import UserMenu from "./UserMenu.vue";

const props = withDefaults(defineProps<{ mobile?: boolean }>(), { mobile: false });

const route = useRoute();
const ui = useUiStore();
const session = useSessionStore();
const branding = useBrandingStore();
const actions = useUserActionsStore();
const { data: stats } = useUserStatsQuery();

const collapsed = computed(() => !props.mobile && ui.sidebarCollapsed);

interface NavItem {
  name: string;
  label: string;
  icon: Component;
  permission?: PlatformPermission;
  count?: number;
}

// Only pages the person may open in this workspace.
const nav = computed(() => {
  const items: NavItem[] = [
    { name: "dashboard", label: "Overview", icon: LayoutDashboard },
    {
      name: "users",
      label: "Users",
      icon: Users,
      permission: PERMISSIONS.usersRead,
      count: stats.value?.total,
    },
    { name: "roles", label: "Roles", icon: ShieldCheck, permission: PERMISSIONS.rolesRead },
    { name: "company", label: "Branding", icon: Palette, permission: PERMISSIONS.brandingManage },
    { name: "settings", label: "Settings", icon: Settings },
  ];
  return items.filter((item) => !item.permission || session.can(item.permission));
});
const canInvite = computed(() => session.can(PERMISSIONS.usersManage));

const brandName = computed(() => branding.brandName ?? session.workspace?.companyName ?? "");
const subtitle = computed(() => branding.active?.tagline?.trim() || "User Management");

function isActive(name: string): boolean {
  return route.name === name;
}

function navigate(): void {
  ui.mobileNavOpen = false;
}
</script>

<template>
  <div
    data-app-sidebar
    :data-sidebar-style="branding.active?.sidebarStyle ?? 'Default'"
    :class="
      cn(
        'flex h-full flex-col bg-sidebar text-sidebar-foreground',
        collapsed ? 'w-[68px]' : mobile ? 'w-full' : 'w-64',
      )
    "
  >
    <!-- Workspace -->
    <div
      :class="
        cn(
          'flex h-16 shrink-0 items-center gap-3 border-b border-sidebar-border',
          collapsed ? 'justify-center px-2' : 'px-4',
        )
      "
    >
      <CompanyMark :name="brandName" :logo-url="branding.logoUrl" />
      <div v-if="!collapsed" class="grid min-w-0 leading-tight">
        <span class="truncate text-sm font-semibold text-sidebar-accent-foreground">
          {{ brandName }}
        </span>
        <span class="truncate text-xs text-muted-foreground" :title="subtitle">{{ subtitle }}</span>
      </div>
    </div>

    <!-- Navigation -->
    <nav class="flex-1 overflow-y-auto px-3 py-4" aria-label="Main">
      <p
        v-if="!collapsed"
        class="mb-2 px-2 text-[11px] font-medium tracking-wider text-muted-foreground uppercase"
      >
        Workspace
      </p>
      <ul class="grid gap-0.5">
        <li v-for="item in nav" :key="item.name">
          <Tooltip :content="item.label" side="right" :disabled="!collapsed">
            <RouterLink
              :to="{ name: item.name }"
              :aria-current="isActive(item.name) ? 'page' : undefined"
              :class="
                cn(
                  'group flex h-9 items-center gap-3 rounded-lg px-2.5 text-sm font-medium transition-colors outline-none focus-visible:ring-[3px] focus-visible:ring-ring/40',
                  isActive(item.name)
                    ? 'bg-sidebar-accent text-sidebar-accent-foreground shadow-xs'
                    : 'hover:bg-sidebar-accent/60 hover:text-sidebar-accent-foreground',
                  collapsed && 'justify-center px-0',
                )
              "
              @click="navigate"
            >
              <component
                :is="item.icon"
                :class="
                  cn(
                    'size-4 shrink-0',
                    isActive(item.name)
                      ? 'text-primary'
                      : 'text-muted-foreground group-hover:text-foreground',
                  )
                "
              />
              <template v-if="!collapsed">
                <span class="flex-1 truncate">{{ item.label }}</span>
                <span
                  v-if="item.count !== undefined"
                  class="rounded-md bg-background/70 px-1.5 py-0.5 text-[11px] text-muted-foreground tabular ring-1 ring-sidebar-border"
                >
                  {{ item.count }}
                </span>
              </template>
            </RouterLink>
          </Tooltip>
        </li>
      </ul>

      <template v-if="canInvite">
        <p
          v-if="!collapsed"
          class="mt-6 mb-2 px-2 text-[11px] font-medium tracking-wider text-muted-foreground uppercase"
        >
          Quick actions
        </p>
        <div v-else class="my-3 h-px bg-sidebar-border" />
        <Tooltip content="Invite user" side="right" :disabled="!collapsed">
          <button
            type="button"
            :class="
              cn(
                'flex h-9 w-full cursor-pointer items-center gap-3 rounded-lg px-2.5 text-sm font-medium transition-colors outline-none hover:bg-sidebar-accent/60 hover:text-sidebar-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/40',
                collapsed && 'justify-center px-0',
              )
            "
            @click="
              actions.invite();
              navigate();
            "
          >
            <UserPlus class="size-4 shrink-0 text-muted-foreground" />
            <span v-if="!collapsed">Invite user</span>
          </button>
        </Tooltip>
      </template>
    </nav>

    <!-- Footer -->
    <div class="grid shrink-0 gap-1 border-t border-sidebar-border p-3">
      <Tooltip
        v-if="!mobile"
        :content="collapsed ? 'Expand sidebar' : 'Collapse sidebar'"
        side="right"
      >
        <button
          type="button"
          :class="
            cn(
              'flex h-8 cursor-pointer items-center gap-3 rounded-lg px-2.5 text-xs text-muted-foreground transition-colors outline-none hover:bg-sidebar-accent/60 hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/40',
              collapsed && 'justify-center px-0',
            )
          "
          :aria-label="collapsed ? 'Expand sidebar' : 'Collapse sidebar'"
          :aria-expanded="!collapsed"
          @click="ui.sidebarCollapsed = !ui.sidebarCollapsed"
        >
          <PanelLeft class="size-4" />
          <span v-if="!collapsed">Collapse</span>
        </button>
      </Tooltip>
      <UserMenu variant="sidebar" :collapsed="collapsed" />
    </div>
  </div>
</template>
