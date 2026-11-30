<script setup lang="ts">
import { Building2, Monitor, Moon, Sun } from "@lucide/vue";

import {
  Button,
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui";
import { useTheme, type ThemePreference } from "@/composables/useTheme";

const { preference } = useTheme();

const options: { value: ThemePreference; label: string; icon: typeof Sun }[] = [
  { value: "company", label: "Company default", icon: Building2 },
  { value: "light", label: "Light", icon: Sun },
  { value: "dark", label: "Dark", icon: Moon },
  { value: "auto", label: "System", icon: Monitor },
];
</script>

<template>
  <DropdownMenu>
    <DropdownMenuTrigger as-child>
      <Button variant="ghost" size="icon-sm" aria-label="Change theme">
        <Sun class="dark:hidden" />
        <Moon class="hidden dark:block" />
      </Button>
    </DropdownMenuTrigger>
    <DropdownMenuContent align="end" class="min-w-36">
      <DropdownMenuItem
        v-for="option in options"
        :key="option.value"
        :class="preference === option.value ? 'font-medium text-foreground' : undefined"
        @select="preference = option.value"
      >
        <component :is="option.icon" />
        {{ option.label }}
        <span v-if="preference === option.value" class="ml-auto size-1.5 rounded-full bg-primary" />
      </DropdownMenuItem>
    </DropdownMenuContent>
  </DropdownMenu>
</template>
