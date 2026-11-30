<script setup lang="ts">
import { LayoutDashboard, Moon, Palette, Search, Sun, Users } from "@lucide/vue";
import { computed, ref, useId } from "vue";

import CompanyMark from "@/components/shared/CompanyMark.vue";
import { Avatar, Badge, Button, Input } from "@/components/ui";
import { previewStylesheet } from "@/lib/theme/branding";
import { cn } from "@/lib/utils";
import type { CompanyBrandingSettings } from "@/types/api";

/** A miniature copy of the app, styled with the draft settings only (scoped CSS). */
const props = defineProps<{
  settings: CompanyBrandingSettings;
  companyName: string;
  logoUrl: string | null;
}>();

const mode = ref<"light" | "dark">(
  document.documentElement.classList.contains("dark") ? "dark" : "light",
);
const scope = `bp-${useId().replace(/[^\w-]/g, "")}`;
const stylesheet = computed(() =>
  previewStylesheet(props.settings, `[data-brand-preview="${scope}"]`),
);
const name = computed(() => props.settings.displayName?.trim() || props.companyName);
</script>

<template>
  <div class="grid gap-3">
    <div class="flex items-center justify-between">
      <p class="text-sm font-medium">Live preview</p>
      <div
        class="flex rounded-lg border bg-muted/50 p-0.5"
        role="radiogroup"
        aria-label="Preview mode"
      >
        <button
          v-for="m in ['light', 'dark'] as const"
          :key="m"
          type="button"
          role="radio"
          :aria-checked="mode === m"
          :class="
            cn(
              'flex cursor-pointer items-center gap-1.5 rounded-md px-2.5 py-1 text-xs font-medium text-muted-foreground transition-colors',
              mode === m && 'bg-card text-foreground shadow-xs',
            )
          "
          @click="mode = m"
        >
          <Sun v-if="m === 'light'" class="size-3.5" />
          <Moon v-else class="size-3.5" />
          {{ m === "light" ? "Light" : "Dark" }}
        </button>
      </div>
    </div>

    <component :is="'style'">{{ stylesheet }}</component>

    <div
      :data-brand-preview="scope"
      :class="
        cn(
          'overflow-hidden rounded-xl border bg-background text-foreground shadow-lg',
          mode === 'dark' ? 'dark' : 'light',
        )
      "
      :style="{ fontFamily: 'var(--font-sans)', zoom: settings.density === 'Compact' ? 0.94 : 1 }"
      aria-label="Preview of the app with your branding"
      role="img"
    >
      <div class="grid h-[380px] grid-cols-[38%_1fr] text-[13px]">
        <!-- Sidebar -->
        <div
          data-app-sidebar
          class="flex flex-col border-r border-sidebar-border bg-sidebar text-sidebar-foreground"
        >
          <div class="flex items-center gap-2 border-b border-sidebar-border px-3 py-3">
            <CompanyMark :name="name" :logo-url="logoUrl" size="sm" />
            <div class="grid min-w-0 leading-tight">
              <span class="truncate text-xs font-semibold text-sidebar-accent-foreground">{{
                name
              }}</span>
              <span class="truncate text-[10px] text-muted-foreground">
                {{ settings.tagline || "User Management" }}
              </span>
            </div>
          </div>
          <div class="grid gap-0.5 p-2">
            <span
              class="flex items-center gap-2 rounded-md bg-sidebar-accent px-2 py-1.5 font-medium text-sidebar-accent-foreground"
            >
              <LayoutDashboard class="size-3.5 text-primary" /> Overview
            </span>
            <span class="flex items-center gap-2 rounded-md px-2 py-1.5">
              <Users class="size-3.5 text-muted-foreground" /> Users
            </span>
            <span class="flex items-center gap-2 rounded-md px-2 py-1.5">
              <Palette class="size-3.5 text-muted-foreground" /> Branding
            </span>
          </div>
          <div class="mt-auto flex items-center gap-2 border-t border-sidebar-border p-2.5">
            <Avatar name="Jane Cooper" size="xs" />
            <span class="truncate text-[11px]">Jane Cooper</span>
          </div>
        </div>

        <!-- Main -->
        <div class="flex min-w-0 flex-col">
          <div class="flex items-center justify-between gap-2 border-b px-3 py-2.5">
            <span class="truncate font-medium">Overview</span>
            <span
              class="flex h-6 items-center gap-1 rounded-md border bg-card px-2 text-[10px] text-muted-foreground"
            >
              <Search class="size-3" /> Search
            </span>
          </div>
          <div class="grid content-start gap-3 overflow-hidden p-3">
            <div
              class="rounded-lg border border-primary/20 bg-gradient-to-br from-primary/10 via-card to-card p-3"
            >
              <p class="font-semibold">Welcome to {{ name }}</p>
              <p class="mt-0.5 line-clamp-2 text-[11px] text-muted-foreground">
                {{
                  settings.welcomeMessage ||
                  settings.tagline ||
                  "Your welcome message appears here."
                }}
              </p>
            </div>
            <div class="grid gap-2.5 rounded-lg border bg-card p-3">
              <div class="flex items-center gap-2">
                <Avatar name="Amara Okafor" size="sm" />
                <div class="grid min-w-0 leading-tight">
                  <span class="truncate font-medium">Amara Okafor</span>
                  <span class="truncate text-[11px] text-muted-foreground">amara@company.com</span>
                </div>
              </div>
              <div class="flex flex-wrap gap-1.5">
                <Badge>Admin</Badge>
                <Badge variant="success" dot>Active</Badge>
              </div>
              <Input model-value="Search users…" class="h-7 text-xs" readonly tabindex="-1" />
              <div class="flex gap-2">
                <Button size="sm" class="h-7 px-2.5 text-xs" tabindex="-1">Invite user</Button>
                <Button size="sm" variant="outline" class="h-7 px-2.5 text-xs" tabindex="-1"
                  >Export</Button
                >
              </div>
              <a class="text-xs text-primary underline-offset-2 hover:underline">View all users</a>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
