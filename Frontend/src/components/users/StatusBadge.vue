<script setup lang="ts">
import { Badge } from "@/components/ui";
import type { UserDto } from "@/types/api";

defineProps<{ user: Pick<UserDto, "isActive" | "mustChangePassword"> }>();
</script>

<template>
  <div class="flex flex-wrap items-center gap-1.5">
    <Badge :variant="user.isActive ? 'success' : 'destructive'" dot>
      {{ user.isActive ? "Active" : "Inactive" }}
    </Badge>
    <Badge v-if="user.mustChangePassword" variant="warning">Invite pending</Badge>
  </div>
</template>
