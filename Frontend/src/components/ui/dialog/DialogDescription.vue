<script setup lang="ts">
import { reactiveOmit } from "@vueuse/core";
import { DialogDescription, type DialogDescriptionProps } from "reka-ui";
import type { HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = defineProps<DialogDescriptionProps & { class?: HTMLAttributes["class"] }>();
const delegated = reactiveOmit(props, "class");
</script>

<template>
  <DialogDescription
    data-slot="dialog-description"
    v-bind="delegated"
    :class="cn('text-sm leading-relaxed text-muted-foreground', props.class)"
  >
    <slot />
  </DialogDescription>
</template>
