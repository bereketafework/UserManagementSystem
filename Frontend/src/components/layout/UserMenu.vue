<script setup lang="ts">
import {
  ChevronsUpDown,
  CircleHelp,
  Link2,
  LogOut,
  Mail,
  Palette,
  Settings,
  ShieldCheck,
} from "@lucide/vue";
import { useRouter } from "vue-router";

import {
  Avatar,
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui";
import { useSessionActions } from "@/composables/useSessionActions";
import { cn } from "@/lib/utils";
import { useBrandingStore } from "@/stores/branding";
import { useSessionStore } from "@/stores/session";

withDefaults(defineProps<{ variant?: "sidebar" | "avatar"; collapsed?: boolean }>(), {
  variant: "avatar",
  collapsed: false,
});

const session = useSessionStore();
const branding = useBrandingStore();

function openExternal(url: string): void {
  window.open(url, "_blank", "noopener,noreferrer");
}
const router = useRouter();
const { copySignInLink, signOut } = useSessionActions();
</script>

<template>
  <DropdownMenu>
    <DropdownMenuTrigger
      :class="
        cn(
          'flex cursor-pointer items-center gap-3 rounded-lg text-left outline-none focus-visible:ring-[3px] focus-visible:ring-ring/40',
          variant === 'sidebar'
            ? 'w-full p-2 hover:bg-sidebar-accent data-[state=open]:bg-sidebar-accent'
            : 'rounded-full',
          variant === 'sidebar' && collapsed && 'justify-center p-1.5',
        )
      "
      :aria-label="`Account menu for ${session.profile?.fullName ?? 'you'}`"
    >
      <Avatar :name="session.profile?.fullName" :seed="session.profile?.email" size="sm" />
      <template v-if="variant === 'sidebar' && !collapsed">
        <span class="grid min-w-0 flex-1 leading-tight">
          <span class="truncate text-sm font-medium text-sidebar-accent-foreground">
            {{ session.profile?.fullName }}
          </span>
          <span class="truncate text-xs text-muted-foreground">{{ session.profile?.email }}</span>
        </span>
        <ChevronsUpDown class="size-4 shrink-0 text-muted-foreground" />
      </template>
    </DropdownMenuTrigger>

    <DropdownMenuContent
      :side="variant === 'sidebar' ? 'top' : 'bottom'"
      :align="variant === 'sidebar' ? 'start' : 'end'"
      class="w-64"
    >
      <DropdownMenuLabel class="flex items-center gap-3 py-2 font-normal">
        <Avatar :name="session.profile?.fullName" :seed="session.profile?.email" />
        <span class="grid min-w-0 leading-tight">
          <span class="truncate text-sm font-medium text-foreground">{{
            session.profile?.fullName
          }}</span>
          <span class="truncate text-xs">{{ session.profile?.email }}</span>
        </span>
      </DropdownMenuLabel>
      <div v-if="session.isAdmin" class="px-2 pb-1.5">
        <span class="inline-flex items-center gap-1 text-xs text-primary">
          <ShieldCheck class="size-3.5" /> Workspace admin
        </span>
      </div>
      <DropdownMenuSeparator />
      <DropdownMenuItem @select="router.push({ name: 'settings', params: { tab: 'profile' } })">
        <Settings /> Account settings
      </DropdownMenuItem>
      <DropdownMenuItem v-if="session.isAdmin" @select="router.push({ name: 'company' })">
        <Palette /> Customize branding
      </DropdownMenuItem>
      <DropdownMenuItem @select="copySignInLink"> <Link2 /> Copy sign-in link </DropdownMenuItem>
      <template v-if="branding.active?.supportEmail || branding.active?.supportUrl">
        <DropdownMenuSeparator />
        <DropdownMenuItem
          v-if="branding.active?.supportEmail"
          @select="openExternal(`mailto:${branding.active.supportEmail}`)"
        >
          <Mail /> Contact support
        </DropdownMenuItem>
        <DropdownMenuItem
          v-if="branding.active?.supportUrl"
          @select="openExternal(branding.active.supportUrl)"
        >
          <CircleHelp /> Help center
        </DropdownMenuItem>
      </template>
      <DropdownMenuSeparator />
      <DropdownMenuItem variant="destructive" @select="signOut">
        <LogOut /> Sign out
      </DropdownMenuItem>
    </DropdownMenuContent>
  </DropdownMenu>
</template>
