<script setup lang="ts">
import { CircleAlert, CircleCheck, Info, TriangleAlert } from "@lucide/vue";
import { computed, type HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = withDefaults(
  defineProps<{
    variant?: "info" | "success" | "warning" | "destructive";
    title?: string;
    class?: HTMLAttributes["class"];
  }>(),
  { variant: "info", title: "" },
);

const styles = {
  info: "border-info/25 bg-info/8 [&>svg]:text-info",
  success: "border-success/25 bg-success/8 [&>svg]:text-success",
  warning: "border-warning/30 bg-warning/10 [&>svg]:text-warning",
  destructive: "border-destructive/25 bg-destructive/8 [&>svg]:text-destructive",
} as const;

const icon = computed(
  () =>
    ({ info: Info, success: CircleCheck, warning: TriangleAlert, destructive: CircleAlert })[
      props.variant
    ],
);
</script>

<template>
  <div
    data-slot="alert"
    :role="variant === 'destructive' || variant === 'warning' ? 'alert' : 'status'"
    :class="
      cn(
        'grid grid-cols-[auto_1fr] items-start gap-x-3 gap-y-0.5 rounded-lg border px-4 py-3 text-sm [&>svg]:mt-0.5 [&>svg]:size-4',
        styles[variant],
        props.class,
      )
    "
  >
    <component :is="icon" aria-hidden="true" />
    <div class="grid gap-0.5">
      <p v-if="title" class="font-medium">{{ title }}</p>
      <div class="leading-relaxed text-foreground/80"><slot /></div>
    </div>
  </div>
</template>
