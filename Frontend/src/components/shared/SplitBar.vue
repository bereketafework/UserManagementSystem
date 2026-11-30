<script setup lang="ts">
import { computed } from "vue";

import { Tooltip } from "@/components/ui";
import { cn } from "@/lib/utils";

/**
 * Thin segmented bar: one whole split into parts, with the names and figures listed
 * beside it (the list doubles as the legend and the table view).
 */
const props = defineProps<{
  label: string;
  parts: { key: string; label: string; value: number; swatch: string }[];
}>();

const total = computed(() => props.parts.reduce((sum, p) => sum + p.value, 0));
const share = (value: number) => (total.value ? Math.round((value / total.value) * 100) : 0);
const summary = computed(
  () =>
    `${props.label}: ` +
    props.parts.map((p) => `${p.label} ${p.value} (${share(p.value)}%)`).join(", "),
);
</script>

<template>
  <div class="grid gap-3">
    <div
      class="flex h-2 w-full gap-0.5 overflow-hidden rounded-full bg-muted"
      role="img"
      :aria-label="summary"
    >
      <template v-for="part in parts" :key="part.key">
        <Tooltip
          v-if="part.value > 0"
          :content="`${part.label}: ${part.value.toLocaleString()} (${share(part.value)}%)`"
        >
          <span
            :class="cn('h-full rounded-full transition-[width] duration-500', part.swatch)"
            :style="{ width: `${(part.value / total) * 100}%` }"
            tabindex="0"
          />
        </Tooltip>
      </template>
    </div>
    <ul class="grid gap-2">
      <li v-for="part in parts" :key="part.key" class="flex items-center gap-2.5 text-sm">
        <span :class="cn('size-2.5 shrink-0 rounded-full', part.swatch)" aria-hidden="true" />
        <span class="flex-1 text-muted-foreground">{{ part.label }}</span>
        <span class="font-medium tabular">{{ part.value.toLocaleString() }}</span>
        <span class="w-10 text-right text-xs text-muted-foreground tabular"
          >{{ share(part.value) }}%</span
        >
      </li>
    </ul>
  </div>
</template>
