<script setup lang="ts">
import { watch } from "vue";

import { useCompanyBrandingQuery } from "@/composables/useBranding";
import { useBrandingStore } from "@/stores/branding";

// Renderless: keeps the applied company look in sync with the server for the
// signed-in company (on sign-in, on refresh and after an admin saves changes).
const store = useBrandingStore();
const { data } = useCompanyBrandingQuery();

watch(
  data,
  (branding) => {
    if (branding) store.apply(branding);
  },
  { immediate: true },
);
</script>

<template>
  <slot />
</template>
