<script setup lang="ts" generic="T extends string">
import { RadioGroupItem, RadioGroupRoot } from "reka-ui";

import { cn } from "@/lib/utils";

/** Radio cards with an optional visual on top - used for every branding choice. */
defineProps<{
  options: readonly { value: T; label: string; description?: string }[];
  label: string;
  columns?: 2 | 3 | 4;
}>();

const model = defineModel<T | undefined>();
</script>

<template>
  <RadioGroupRoot
    v-model="model"
    :aria-label="label"
    :class="
      cn(
        'grid gap-2',
        columns === 2 && 'grid-cols-2',
        columns === 3 && 'grid-cols-3',
        (columns ?? 4) === 4 && 'grid-cols-2 sm:grid-cols-4',
      )
    "
  >
    <RadioGroupItem
      v-for="option in options"
      :key="option.value"
      :value="option.value"
      class="group grid cursor-pointer gap-2 rounded-lg border bg-card p-2.5 text-left transition-[border-color,box-shadow,background-color] outline-none hover:border-ring/50 focus-visible:ring-[3px] focus-visible:ring-ring/30 data-[state=checked]:border-primary data-[state=checked]:bg-primary/[0.04] data-[state=checked]:ring-1 data-[state=checked]:ring-primary"
    >
      <slot name="visual" :option="option" :active="model === option.value" />
      <span class="grid gap-0.5 px-0.5">
        <span class="text-sm font-medium">{{ option.label }}</span>
        <span v-if="option.description" class="text-xs leading-snug text-muted-foreground">
          {{ option.description }}
        </span>
      </span>
    </RadioGroupItem>
  </RadioGroupRoot>
</template>
