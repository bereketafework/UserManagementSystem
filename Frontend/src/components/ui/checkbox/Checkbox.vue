<script setup lang="ts">
import { Check, Minus } from "@lucide/vue";
import { CheckboxIndicator, CheckboxRoot } from "reka-ui";
import type { HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = defineProps<{ disabled?: boolean; class?: HTMLAttributes["class"] }>();
const model = defineModel<boolean | "indeterminate">({ default: false });
</script>

<template>
  <CheckboxRoot
    v-model="model"
    data-slot="checkbox"
    :disabled="disabled"
    :class="
      cn(
        'peer flex size-4 shrink-0 cursor-pointer items-center justify-center rounded-[4px] border border-input bg-card text-primary-foreground shadow-xs transition-[color,box-shadow,border-color,background-color] outline-none focus-visible:ring-[3px] focus-visible:ring-ring/40 disabled:cursor-not-allowed disabled:opacity-50 data-[state=checked]:border-primary data-[state=checked]:bg-primary data-[state=indeterminate]:border-primary data-[state=indeterminate]:bg-primary',
        props.class,
      )
    "
  >
    <CheckboxIndicator class="flex items-center justify-center">
      <Minus v-if="model === 'indeterminate'" class="size-3" stroke-width="3" />
      <Check v-else class="size-3" stroke-width="3" />
    </CheckboxIndicator>
  </CheckboxRoot>
</template>
