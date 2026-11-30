<script setup lang="ts">
import { TooltipProvider } from "reka-ui";

import Toaster from "@/components/ui/sonner/Toaster.vue";
</script>

<template>
  <TooltipProvider :delay-duration="300">
    <RouterView />
    <Toaster />
  </TooltipProvider>
</template>
