<script setup lang="ts">
import { computed, type HTMLAttributes } from "vue";

import { initials } from "@/lib/format";
import { cn } from "@/lib/utils";

/** The company's logo, or its initials on the brand colour when there is no logo. */
const props = withDefaults(
  defineProps<{
    name?: string | null;
    logoUrl?: string | null;
    size?: "sm" | "md" | "lg" | "xl";
    class?: HTMLAttributes["class"];
  }>(),
  { name: "", logoUrl: null, size: "md" },
);

const sizes = {
  sm: "size-7 rounded-md text-[10px]",
  md: "size-8 rounded-lg text-xs",
  lg: "size-10 rounded-lg text-sm",
  xl: "size-16 rounded-xl text-lg",
} as const;

const label = computed(() => initials(props.name));
</script>

<template>
  <span
    :class="
      cn(
        'relative inline-flex shrink-0 items-center justify-center overflow-hidden font-semibold select-none',
        logoUrl
          ? 'bg-white p-0.5 ring-1 ring-black/10 dark:ring-white/15'
          : 'bg-primary text-primary-foreground shadow-sm',
        sizes[size],
        props.class,
      )
    "
    role="img"
    :aria-label="name ? `${name} logo` : 'Company logo'"
  >
    <img v-if="logoUrl" :src="logoUrl" alt="" class="size-full object-contain" draggable="false" />
    <template v-else>{{ label }}</template>
  </span>
</template>
