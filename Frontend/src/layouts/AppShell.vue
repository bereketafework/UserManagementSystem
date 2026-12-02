<script setup lang="ts">
import { ref, watch } from "vue";
import { useRoute, useRouter } from "vue-router";

import AccessSync from "@/components/layout/AccessSync.vue";
import AppHeader from "@/components/layout/AppHeader.vue";
import AppSidebar from "@/components/layout/AppSidebar.vue";
import BrandingSync from "@/components/layout/BrandingSync.vue";
import CommandPalette from "@/components/layout/CommandPalette.vue";
import TopProgress from "@/components/layout/TopProgress.vue";
import { DialogDescription, DialogTitle, Sheet, SheetContent } from "@/components/ui";
import UserActionsHost from "@/components/users/UserActionsHost.vue";
import UserDetailSheet from "@/components/users/UserDetailSheet.vue";
import { cn } from "@/lib/utils";
import { useBrandingStore } from "@/stores/branding";
import { useSessionStore } from "@/stores/session";
import { useUiStore } from "@/stores/ui";

const session = useSessionStore();
const branding = useBrandingStore();
const ui = useUiStore();
const route = useRoute();
const router = useRouter();

// Signed out here, in another tab, or by an expired token: leave the app.
watch(
  () => session.isAuthenticated,
  (authenticated) => {
    if (authenticated) return;
    ui.closeUser();
    ui.commandOpen = false;
    branding.clear();
    const keepPlace = session.endReason !== "signed-out";
    router.replace({ name: "login", query: keepPlace ? { redirect: route.fullPath } : undefined });
  },
);

watch(
  () => route.fullPath,
  () => (ui.mobileNavOpen = false),
);

// Switching workspace swaps the token in place: re-mount everything below so every
// page, query and dialog starts fresh for the new company. (Kept while signing out,
// so nothing re-mounts without a session.)
const workspaceKey = ref(session.workspace?.companyName ?? "");
watch(
  () => session.workspace?.companyName,
  (companyName) => {
    if (companyName) workspaceKey.value = companyName;
  },
);
</script>

<template>
  <a
    href="#main"
    class="sr-only z-[70] rounded-md bg-primary px-3 py-2 text-sm text-primary-foreground focus:not-sr-only focus:fixed focus:top-3 focus:left-3"
  >
    Skip to content
  </a>
  <TopProgress />

  <div :key="workspaceKey" class="flex min-h-dvh">
    <BrandingSync />
    <AccessSync />

    <aside
      :class="
        cn(
          'sticky top-0 hidden h-dvh shrink-0 border-r border-sidebar-border lg:block',
          ui.sidebarCollapsed ? 'w-[68px]' : 'w-64',
        )
      "
    >
      <AppSidebar />
    </aside>

    <Sheet v-model:open="ui.mobileNavOpen">
      <SheetContent side="left" class="w-72 border-sidebar-border p-0" hide-close>
        <DialogTitle class="sr-only">Navigation</DialogTitle>
        <DialogDescription class="sr-only">Main navigation</DialogDescription>
        <AppSidebar mobile />
      </SheetContent>
    </Sheet>

    <div class="flex min-w-0 flex-1 flex-col">
      <AppHeader />
      <main
        id="main"
        tabindex="-1"
        class="mx-auto w-full max-w-7xl flex-1 px-4 py-6 outline-none sm:px-6 lg:px-8 lg:py-8"
      >
        <RouterView v-slot="{ Component }">
          <Transition name="page" mode="out-in">
            <component :is="Component" />
          </Transition>
        </RouterView>
      </main>
    </div>

    <!-- Dialogs render in a portal, outside this layout. -->
    <CommandPalette />
    <UserDetailSheet />
    <UserActionsHost />
  </div>
</template>
