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
  <textarea
    v-model="model"
    data-slot="textarea"
    :aria-invalid="invalid || undefined"
    :class="
      cn(
        'flex min-h-20 w-full rounded-md border border-input bg-card px-3 py-2 text-sm shadow-xs transition-[color,box-shadow,border-color] outline-none',
        'placeholder:text-muted-foreground/70',
        'focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/25',
        'disabled:cursor-not-allowed disabled:opacity-70',
        'aria-invalid:border-destructive aria-invalid:ring-destructive/15',
        props.class,
      )
    "
  />
</template>
