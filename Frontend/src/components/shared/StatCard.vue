<script setup lang="ts">
import type { Component } from "vue";

import { Card, Skeleton } from "@/components/ui";

defineProps<{
  label: string;
  value?: number | null;
  icon: Component;
  caption?: string;
  loading?: boolean;
}>();

const compact = new Intl.NumberFormat(undefined, { notation: "compact", maximumFractionDigits: 1 });
const formatValue = (v: number) => (v >= 10_000 ? compact.format(v) : v.toLocaleString());
</script>

<template>
  <Card class="gap-3 p-5">
    <div class="flex items-center justify-between gap-2">
      <span class="text-sm font-medium text-muted-foreground">{{ label }}</span>
      <span
        class="flex size-8 items-center justify-center rounded-lg bg-muted text-muted-foreground"
      >
        <component :is="icon" class="size-4" />
      </span>
    </div>
    <div class="grid gap-1">
      <Skeleton v-if="loading" class="h-8 w-16" />
      <span v-else class="text-3xl font-semibold tracking-tight">{{
        value == null ? "—" : formatValue(value)
      }}</span>
      <Skeleton v-if="loading" class="h-3.5 w-24" />
      <span v-else-if="caption" class="text-xs text-muted-foreground">{{ caption }}</span>
    </div>
  </Card>
</template>
