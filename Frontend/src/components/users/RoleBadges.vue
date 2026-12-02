<script setup lang="ts">
import { ShieldCheck, User } from "@lucide/vue";
import { computed } from "vue";

import { Badge, Tooltip } from "@/components/ui";
import { SYSTEM_ROLES } from "@/lib/permissions";
import type { RoleRef } from "@/types/api";

const props = withDefaults(
  defineProps<{
    roles: RoleRef[] | null | undefined;
    /** Show at most this many badges, then "+N". */
    max?: number;
  }>(),
  { max: Number.POSITIVE_INFINITY },
);

const isAdministrator = (role: RoleRef) => role.id === SYSTEM_ROLES.administrator;

const sorted = computed(() =>
  [...(props.roles ?? [])].sort(
    (a, b) =>
      Number(isAdministrator(b)) - Number(isAdministrator(a)) || a.name.localeCompare(b.name),
  ),
);
const shown = computed(() => sorted.value.slice(0, props.max));
const hidden = computed(() => sorted.value.slice(props.max));
</script>

<template>
  <div class="flex flex-wrap items-center gap-1.5">
    <Badge
      v-for="role in shown"
      :key="role.id"
      :variant="isAdministrator(role) ? 'default' : 'secondary'"
    >
      <ShieldCheck v-if="isAdministrator(role)" />
      <User v-else />
      {{ role.name }}
    </Badge>
    <Tooltip v-if="hidden.length" :content="hidden.map((r) => r.name).join(', ')">
      <Badge variant="outline" tabindex="0" :aria-label="`${hidden.length} more roles`">
        +{{ hidden.length }}
      </Badge>
    </Tooltip>
    <span v-if="!sorted.length" class="text-xs text-muted-foreground">No role</span>
  </div>
</template>
