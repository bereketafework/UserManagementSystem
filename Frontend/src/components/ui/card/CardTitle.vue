<script setup lang="ts">
import type { HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = withDefaults(defineProps<{ class?: HTMLAttributes["class"]; as?: string }>(), {
  as: "h3",
});
</script>

<template>
  <component
    :is="as"
    data-slot="card-title"
    :class="cn('text-[15px] leading-tight font-semibold tracking-tight', props.class)"
  >
    <slot />
  </component>
</template>
