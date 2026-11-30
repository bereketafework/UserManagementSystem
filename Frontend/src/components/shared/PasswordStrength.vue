<script setup lang="ts">
import { Check, Circle } from "@lucide/vue";
import { computed } from "vue";

import { cn } from "@/lib/utils";
import { passwordRules, passwordScore } from "@/lib/validation";

const props = defineProps<{ value?: string }>();

const score = computed(() => passwordScore(props.value ?? ""));
const checks = computed(() =>
  passwordRules.map((rule) => ({ label: rule.label, ok: rule.test(props.value ?? "") })),
);

const levels = [
  { label: "Too weak", bar: "bg-destructive", text: "text-destructive" },
  { label: "Weak", bar: "bg-destructive", text: "text-destructive" },
  { label: "Fair", bar: "bg-warning", text: "text-warning" },
  { label: "Good", bar: "bg-success", text: "text-success" },
  { label: "Strong", bar: "bg-success", text: "text-success" },
] as const;
const level = computed(() => levels[score.value]!);
</script>

<template>
  <div class="grid gap-2.5" aria-live="polite">
    <div class="flex items-center gap-3">
      <div class="grid flex-1 grid-cols-4 gap-1.5" aria-hidden="true">
        <span
          v-for="i in 4"
          :key="i"
          :class="
            cn(
              'h-1.5 rounded-full bg-muted transition-colors duration-300',
              value && i <= score && level.bar,
            )
          "
        />
      </div>
      <span
        :class="
          cn('w-16 text-right text-xs font-medium', value ? level.text : 'text-muted-foreground')
        "
      >
        {{ value ? level.label : "" }}
      </span>
    </div>
    <ul class="grid grid-cols-1 gap-x-4 gap-y-1.5 sm:grid-cols-2">
      <li
        v-for="check in checks"
        :key="check.label"
        :class="
          cn(
            'flex items-center gap-2 text-xs transition-colors',
            check.ok ? 'text-foreground' : 'text-muted-foreground',
          )
        "
      >
        <span
          :class="
            cn(
              'flex size-4 items-center justify-center rounded-full transition-colors',
              check.ok ? 'bg-success text-white' : 'bg-muted',
            )
          "
        >
          <Check v-if="check.ok" class="size-2.5" stroke-width="3.5" />
          <Circle v-else class="size-1.5 fill-current" />
        </span>
        {{ check.label }}
      </li>
    </ul>
  </div>
</template>
