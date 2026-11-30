<script setup lang="ts">
import { computed, type HTMLAttributes } from "vue";

import { hueFrom, initials } from "@/lib/format";
import { cn } from "@/lib/utils";

const props = withDefaults(
  defineProps<{
    name?: string | null;
    /** Stable seed for the colour (falls back to the name). */
    seed?: string | null;
    size?: "xs" | "sm" | "md" | "lg" | "xl";
    class?: HTMLAttributes["class"];
  }>(),
  { name: "", seed: null, size: "md" },
);

const sizes = {
  xs: "size-6 text-[10px]",
  sm: "size-8 text-[11px]",
  md: "size-9 text-xs",
  lg: "size-12 text-sm",
  xl: "size-16 text-lg",
} as const;

const hue = computed(() => hueFrom(props.seed ?? props.name));
</script>

<template>
  <span
    data-slot="avatar"
    :style="{ '--h': hue }"
    :class="
      cn(
        'relative inline-flex shrink-0 items-center justify-center overflow-hidden rounded-full font-semibold tracking-wide select-none',
        'bg-[oklch(0.93_0.05_var(--h))] text-[oklch(0.42_0.13_var(--h))] ring-1 ring-black/5',
        'dark:bg-[oklch(0.33_0.07_var(--h))] dark:text-[oklch(0.9_0.07_var(--h))] dark:ring-white/10',
        sizes[size],
        props.class,
      )
    "
    :aria-label="name || undefined"
    role="img"
  >
    {{ initials(name) }}
    <slot />
  </span>
</template>
