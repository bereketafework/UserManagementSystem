<script setup lang="ts">
import { reactiveOmit } from "@vueuse/core";
import { TabsTrigger, useForwardProps, type TabsTriggerProps } from "reka-ui";
import type { HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = defineProps<TabsTriggerProps & { class?: HTMLAttributes["class"] }>();
const delegated = reactiveOmit(props, "class");
const forwarded = useForwardProps(delegated);
</script>

<template>
  <TabsTrigger
    data-slot="tabs-trigger"
    v-bind="forwarded"
    :class="
      cn(
        'inline-flex h-10 cursor-pointer items-center gap-2 rounded-t-md px-3 text-sm font-medium whitespace-nowrap text-muted-foreground transition-colors outline-none hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/40 disabled:pointer-events-none disabled:opacity-50 data-[state=active]:text-foreground [&_svg]:size-4',
        props.class,
      )
    "
  >
    <slot />
  </TabsTrigger>
</template>
