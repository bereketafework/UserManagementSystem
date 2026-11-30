<script setup lang="ts">
import type { HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = defineProps<{
  class?: HTMLAttributes["class"];
  invalid?: boolean;
}>();

const model = defineModel<string>();
</script>

<template>
  <input
    v-model="model"
    data-slot="input"
    :aria-invalid="invalid || undefined"
    :class="
      cn(
        'flex h-9 w-full min-w-0 rounded-md border border-input bg-card px-3 py-1 text-sm shadow-xs transition-[color,box-shadow,border-color] outline-none',
        'selection:bg-primary/20 placeholder:text-muted-foreground/70',
        'focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/25',
        'disabled:cursor-not-allowed disabled:bg-muted/60 disabled:opacity-70',
        'aria-invalid:border-destructive aria-invalid:ring-destructive/15 aria-invalid:focus-visible:ring-destructive/25',
        props.class,
      )
    "
  />
</template>
