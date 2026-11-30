<script setup lang="ts">
import type { HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = defineProps<{ class?: HTMLAttributes["class"]; colspan?: number }>();
</script>

<template>
  <td
    data-slot="table-cell"
    :colspan="colspan"
    :class="cn('px-4 py-3 align-middle whitespace-nowrap first:pl-5 last:pr-5', props.class)"
  >
    <slot />
  </td>
</template>
