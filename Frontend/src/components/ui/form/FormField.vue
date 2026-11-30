<script setup lang="ts">
import { computed, useId, type HTMLAttributes } from "vue";

import { Label } from "@/components/ui/label";
import { cn } from "@/lib/utils";

const props = defineProps<{
  label?: string;
  error?: string;
  hint?: string;
  optional?: boolean;
  id?: string;
  class?: HTMLAttributes["class"];
}>();

const generatedId = useId();
const fieldId = computed(() => props.id ?? generatedId);
const describedBy = computed(() =>
  props.error ? `${fieldId.value}-error` : props.hint ? `${fieldId.value}-hint` : undefined,
);
</script>

<template>
  <div data-slot="form-field" :class="cn('grid gap-2', props.class)">
    <div v-if="label || $slots.aside" class="flex min-h-4 items-center justify-between gap-2">
      <Label v-if="label" :for="fieldId" :class="error ? 'text-destructive' : undefined">
        {{ label }}
        <span v-if="optional" class="font-normal text-muted-foreground">(optional)</span>
      </Label>
      <slot name="aside" />
    </div>

    <slot :id="fieldId" :invalid="!!error" :described-by="describedBy" />

    <Transition
      enter-active-class="transition duration-150 ease-out"
      enter-from-class="-translate-y-1 opacity-0"
    >
      <p
        v-if="error"
        :id="`${fieldId}-error`"
        role="alert"
        class="text-[13px] leading-snug text-destructive"
      >
        {{ error }}
      </p>
      <p
        v-else-if="hint"
        :id="`${fieldId}-hint`"
        class="text-[13px] leading-snug text-muted-foreground"
      >
        {{ hint }}
      </p>
    </Transition>
  </div>
</template>
