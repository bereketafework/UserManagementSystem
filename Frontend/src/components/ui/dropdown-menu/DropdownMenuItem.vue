<script setup lang="ts">
import { reactiveOmit } from "@vueuse/core";
import {
  DropdownMenuItem,
  useForwardPropsEmits,
  type DropdownMenuItemEmits,
  type DropdownMenuItemProps,
} from "reka-ui";
import type { HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = defineProps<
  DropdownMenuItemProps & {
    class?: HTMLAttributes["class"];
    variant?: "default" | "destructive";
    shortcut?: string;
  }
>();
const emits = defineEmits<DropdownMenuItemEmits>();

const delegated = reactiveOmit(props, "class", "variant", "shortcut");
const forwarded = useForwardPropsEmits(delegated, emits);
</script>

<template>
  <DropdownMenuItem
    data-slot="dropdown-menu-item"
    v-bind="forwarded"
    :class="
      cn(
        'relative flex cursor-pointer items-center gap-2.5 rounded-md px-2 py-1.5 text-sm outline-none select-none data-disabled:pointer-events-none data-disabled:opacity-50 data-highlighted:bg-accent data-highlighted:text-accent-foreground [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*=size-])]:size-4 [&_svg:not([class*=text-])]:text-muted-foreground',
        variant === 'destructive' &&
          'text-destructive data-highlighted:bg-destructive/10 data-highlighted:text-destructive [&_svg:not([class*=text-])]:text-destructive',
        props.class,
      )
    "
  >
    <slot />
    <span v-if="shortcut" class="ml-auto text-xs tracking-widest text-muted-foreground">
      {{ shortcut }}
    </span>
  </DropdownMenuItem>
</template>
