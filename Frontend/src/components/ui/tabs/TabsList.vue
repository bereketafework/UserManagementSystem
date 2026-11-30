<script setup lang="ts">
import { reactiveOmit } from "@vueuse/core";
import { TabsIndicator, TabsList, type TabsListProps } from "reka-ui";
import type { HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = defineProps<TabsListProps & { class?: HTMLAttributes["class"] }>();
const delegated = reactiveOmit(props, "class");
</script>

<template>
  <TabsList
    data-slot="tabs-list"
    v-bind="delegated"
    :class="cn('relative flex items-center gap-1 border-b', props.class)"
  >
    <slot />
    <!-- Animated underline that slides to the active tab. -->
    <TabsIndicator
      class="absolute bottom-0 left-0 h-0.5 w-(--reka-tabs-indicator-size) translate-x-(--reka-tabs-indicator-position) rounded-full transition-[width,translate] duration-300"
    >
      <div class="h-full w-full rounded-full bg-primary" />
    </TabsIndicator>
  </TabsList>
</template>
