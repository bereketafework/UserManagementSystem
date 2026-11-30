<script setup lang="ts">
import { ArrowLeft, Compass } from "@lucide/vue";
import { useRouter } from "vue-router";

import AppLogo from "@/components/shared/AppLogo.vue";
import { Button } from "@/components/ui";

const router = useRouter();
</script>

<template>
  <div
    class="relative flex min-h-dvh flex-col items-center justify-center overflow-hidden px-6 text-center"
  >
    <div
      class="absolute inset-0 bg-grid [mask-image:radial-gradient(ellipse_at_center,black,transparent_70%)] text-foreground/[0.04]"
      aria-hidden="true"
    />
    <div class="relative grid justify-items-center gap-6">
      <AppLogo :size="40" />
      <span
        class="flex size-12 items-center justify-center rounded-xl border bg-card text-muted-foreground shadow-sm"
      >
        <Compass class="size-5" />
      </span>
      <div class="grid gap-2">
        <p class="text-sm font-medium text-primary">404</p>
        <h1 class="text-3xl font-semibold tracking-tight">Page not found</h1>
        <p class="max-w-sm text-sm text-muted-foreground">
          The page you're looking for doesn't exist or has moved.
        </p>
      </div>
      <div class="flex gap-2">
        <Button variant="outline" @click="router.back()"><ArrowLeft /> Go back</Button>
        <Button as-child><RouterLink to="/">Take me home</RouterLink></Button>
      </div>
    </div>
  </div>
</template>
