<script setup lang="ts">
import { ChevronRight, Menu, Search } from "@lucide/vue";
import { computed } from "vue";
import { useRoute } from "vue-router";

import { Button, Kbd, Separator } from "@/components/ui";
import { useBrandingStore } from "@/stores/branding";
import { useSessionStore } from "@/stores/session";
import { useUiStore } from "@/stores/ui";

import ThemeToggle from "./ThemeToggle.vue";
import UserMenu from "./UserMenu.vue";

const route = useRoute();
const ui = useUiStore();
const session = useSessionStore();
const branding = useBrandingStore();

const isMac = typeof navigator !== "undefined" && /Mac|iPhone|iPad/.test(navigator.userAgent);
const shortcut = computed(() => (isMac ? "⌘K" : "Ctrl K"));
</script>

<template>
  <header
    class="sticky top-0 z-30 flex h-16 shrink-0 items-center gap-3 border-b bg-background/80 px-4 backdrop-blur-lg sm:px-6 lg:px-8"
  >
    <Button
      variant="ghost"
      size="icon-sm"
      class="-ml-1 lg:hidden"
      aria-label="Open navigation"
      @click="ui.mobileNavOpen = true"
    >
      <Menu />
    </Button>

    <nav aria-label="Breadcrumb" class="flex min-w-0 items-center gap-1.5 text-sm">
      <span class="hidden max-w-48 truncate text-muted-foreground sm:inline">
        {{ branding.brandName ?? session.workspace?.companyName }}
      </span>
      <ChevronRight class="hidden size-3.5 shrink-0 text-muted-foreground/60 sm:block" />
      <span class="truncate font-medium" aria-current="page">{{ route.meta.title }}</span>
    </nav>

    <div class="ml-auto flex items-center gap-1.5 sm:gap-2">
      <button
        type="button"
        class="hidden h-9 w-64 cursor-pointer items-center gap-2 rounded-lg border bg-card px-3 text-sm text-muted-foreground shadow-xs transition-colors outline-none hover:border-ring/40 hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/40 md:flex"
        @click="ui.commandOpen = true"
      >
        <Search class="size-4" />
        <span class="flex-1 text-left">Search or jump to…</span>
        <Kbd>{{ shortcut }}</Kbd>
      </button>
      <Button
        variant="ghost"
        size="icon-sm"
        class="md:hidden"
        aria-label="Search"
        @click="ui.commandOpen = true"
      >
        <Search />
      </Button>
      <ThemeToggle />
      <Separator orientation="vertical" class="mx-1 h-5! w-px" />
      <UserMenu />
    </div>
  </header>
</template>
