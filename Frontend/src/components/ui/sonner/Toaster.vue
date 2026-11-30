<script setup lang="ts">
import { Toaster } from "vue-sonner";

import { useTheme } from "@/composables/useTheme";

const { resolved } = useTheme();
</script>

<template>
  <Toaster
    :theme="resolved"
    position="bottom-right"
    rich-colors
    close-button
    :duration="5000"
    :toast-options="{
      style: {
        borderRadius: 'calc(var(--radius) + 2px)',
        fontFamily: 'var(--font-sans)',
      },
    }"
  />
</template>
