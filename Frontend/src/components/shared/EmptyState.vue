<script setup lang="ts">
import type { Component, HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = defineProps<{
  icon: Component;
  title: string;
  description?: string;
  tone?: "default" | "destructive";
  class?: HTMLAttributes["class"];
}>();
</script>

<template>
  <div :class="cn('flex flex-col items-center justify-center px-6 py-14 text-center', props.class)">
    <div class="relative mb-4">
      <div
        :class="
          cn(
            'absolute inset-0 scale-150 rounded-full blur-xl',
            tone === 'destructive' ? 'bg-destructive/10' : 'bg-primary/10',
          )
        "
        aria-hidden="true"
      />
      <span
        :class="
          cn(
            'relative flex size-12 items-center justify-center rounded-xl border bg-card shadow-sm',
            tone === 'destructive' ? 'text-destructive' : 'text-muted-foreground',
          )
        "
      >
        <component :is="icon" class="size-5" />
      </span>
    </div>
    <h3 class="text-sm font-semibold">{{ title }}</h3>
    <p v-if="description" class="mt-1 max-w-sm text-sm text-muted-foreground">{{ description }}</p>
    <div v-if="$slots.default" class="mt-5 flex flex-wrap items-center justify-center gap-2">
      <slot />
    </div>
  </div>
</template>
