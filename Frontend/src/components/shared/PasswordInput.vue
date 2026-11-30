<script setup lang="ts">
import { Eye, EyeOff } from "@lucide/vue";
import { ref } from "vue";

import { Input } from "@/components/ui";

defineOptions({ inheritAttrs: false });

defineProps<{ invalid?: boolean }>();

const model = defineModel<string>();
const visible = ref(false);
</script>

<template>
  <div class="relative">
    <Input
      v-model="model"
      v-bind="$attrs"
      :type="visible ? 'text' : 'password'"
      :invalid="invalid"
      class="pr-10"
      spellcheck="false"
      autocapitalize="off"
    />
    <button
      type="button"
      class="absolute inset-y-0 right-0 flex w-10 cursor-pointer items-center justify-center rounded-r-md text-muted-foreground transition-colors outline-none hover:text-foreground focus-visible:text-foreground"
      :aria-label="visible ? 'Hide password' : 'Show password'"
      :aria-pressed="visible"
      @click="visible = !visible"
    >
      <EyeOff v-if="visible" class="size-4" />
      <Eye v-else class="size-4" />
    </button>
  </div>
</template>
