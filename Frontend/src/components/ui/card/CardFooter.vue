<script setup lang="ts">
import type { HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = defineProps<{ class?: HTMLAttributes["class"] }>();
</script>

<template>
  <div
    data-slot="card-footer"
    :class="
      cn(
        'flex items-center gap-2 rounded-b-xl border-t bg-muted/40 px-5 py-3.5 sm:px-6',
        props.class,
      )
    "
  >
    <slot />
  </div>
</template>
