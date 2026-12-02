<script setup lang="ts">
import { watch } from "vue";
import { useRoute, useRouter } from "vue-router";
import { toast } from "vue-sonner";

import { useAccessQuery } from "@/composables/useAccess";
import { useSessionStore } from "@/stores/session";

// Renderless: loads the signed-in person's live permissions (GET /access/me) after
// sign-in, after a workspace switch and on refresh, and leaves the current page when
// a role change means the person may no longer open it.
const session = useSessionStore();
const route = useRoute();
const router = useRouter();

useAccessQuery();

watch(
  () => !!route.meta.requiresPermission && !session.can(route.meta.requiresPermission),
  (blocked) => {
    if (!blocked || !session.isAuthenticated) return;
    toast.info("You no longer have access to that page.");
    void router.replace({ name: "dashboard" });
  },
);
</script>

<template>
  <slot />
</template>
