<script setup lang="ts">
import { ShieldCheck, User } from "@lucide/vue";

import { Badge, Checkbox } from "@/components/ui";
import { pluralize } from "@/lib/utils";
import type { RoleDto } from "@/types/api";

/** Pick any number of the company's roles (GET /roles). */
defineProps<{ roles: RoleDto[]; disabled?: boolean }>();
const model = defineModel<string[]>({ default: () => [] });

function toggle(id: string, checked: boolean): void {
  const rest = model.value.filter((value) => value !== id);
  model.value = checked ? [...rest, id] : rest;
}

function summary(role: RoleDto): string {
  if (role.description?.trim()) return role.description;
  if (role.grantsAllPermissions) return "Every permission in every product the company uses.";
  return pluralize(role.permissions.length, "permission");
}
</script>

<template>
  <div role="group" aria-label="Roles" class="grid gap-2 sm:grid-cols-2">
    <label
      v-for="role in roles"
      :key="role.id"
      :class="[
        'flex gap-3 rounded-lg border bg-card p-3.5 transition-[border-color,box-shadow,background-color] has-[[data-state=checked]]:border-primary has-[[data-state=checked]]:bg-primary/[0.04] has-[[data-state=checked]]:ring-1 has-[[data-state=checked]]:ring-primary',
        disabled ? 'cursor-not-allowed opacity-60' : 'cursor-pointer hover:border-ring/50',
      ]"
    >
      <Checkbox
        class="mt-0.5"
        :model-value="model.includes(role.id)"
        :disabled="disabled"
        @update:model-value="(value) => toggle(role.id, value === true)"
      />
      <span class="grid min-w-0 gap-0.5">
        <span class="flex items-center gap-1.5 text-sm font-medium">
          <ShieldCheck v-if="role.grantsAllPermissions" class="size-3.5 text-primary" />
          <User v-else class="size-3.5 text-muted-foreground" />
          <span class="truncate">{{ role.name }}</span>
          <Badge v-if="role.isSystem" variant="outline" class="px-1.5 py-0 text-[10px]"
            >System</Badge
          >
        </span>
        <span class="text-xs leading-snug text-muted-foreground">{{ summary(role) }}</span>
      </span>
    </label>
  </div>
</template>
