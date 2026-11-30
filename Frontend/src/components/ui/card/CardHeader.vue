<script setup lang="ts">
import type { HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = defineProps<{ class?: HTMLAttributes["class"] }>();
</script>

<template>
  <div
    data-slot="card-header"
    :class="cn('flex items-start gap-4 px-5 pt-5 sm:px-6 sm:pt-6', props.class)"
  >
    <div class="grid min-w-0 flex-1 gap-1">
      <slot />
    </div>
    <div v-if="$slots.action" class="flex shrink-0 items-center gap-2">
      <slot name="action" />
    </div>
  </div>
</template>
