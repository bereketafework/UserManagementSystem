<script setup lang="ts">
import { ShieldCheck, User } from "@lucide/vue";
import { RadioGroupIndicator, RadioGroupItem, RadioGroupRoot } from "reka-ui";

import type { UserRole } from "@/types/api";

defineProps<{ disabled?: boolean }>();
const model = defineModel<UserRole | undefined>();

const options = [
  {
    value: "Member" as const,
    title: "Member",
    description: "Can sign in and view the team directory.",
    icon: User,
  },
  {
    value: "Admin" as const,
    title: "Admin",
    description: "Can also invite, edit, deactivate and remove users.",
    icon: ShieldCheck,
  },
];
</script>

<template>
  <RadioGroupRoot
    v-model="model"
    :disabled="disabled"
    class="grid gap-2 sm:grid-cols-2"
    aria-label="Role"
  >
    <RadioGroupItem
      v-for="option in options"
      :key="option.value"
      :value="option.value"
      class="group relative flex cursor-pointer gap-3 rounded-lg border bg-card p-3.5 text-left transition-[border-color,box-shadow,background-color] outline-none hover:border-ring/50 focus-visible:ring-[3px] focus-visible:ring-ring/30 disabled:cursor-not-allowed disabled:opacity-60 data-[state=checked]:border-primary data-[state=checked]:bg-primary/[0.04] data-[state=checked]:ring-1 data-[state=checked]:ring-primary"
    >
      <span
        class="flex size-8 shrink-0 items-center justify-center rounded-md bg-muted text-muted-foreground transition-colors group-data-[state=checked]:bg-primary group-data-[state=checked]:text-primary-foreground"
      >
        <component :is="option.icon" class="size-4" />
      </span>
      <span class="grid gap-0.5 pr-5">
        <span class="text-sm font-medium">{{ option.title }}</span>
        <span class="text-xs leading-snug text-muted-foreground">{{ option.description }}</span>
      </span>
      <span
        class="absolute top-3.5 right-3.5 flex size-4 items-center justify-center rounded-full border border-input group-data-[state=checked]:border-primary"
      >
        <RadioGroupIndicator class="size-2 rounded-full bg-primary" />
      </span>
    </RadioGroupItem>
  </RadioGroupRoot>
</template>
