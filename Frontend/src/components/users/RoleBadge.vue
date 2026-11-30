<script setup lang="ts">
import { ShieldCheck, User } from "@lucide/vue";

import { Badge } from "@/components/ui";
import type { UserRole } from "@/types/api";

defineProps<{ role: UserRole }>();
</script>

<template>
  <Badge :variant="role === 'Admin' ? 'default' : 'secondary'">
    <ShieldCheck v-if="role === 'Admin'" />
    <User v-else />
    {{ role === "Admin" ? "Admin" : "Member" }}
  </Badge>
</template>
