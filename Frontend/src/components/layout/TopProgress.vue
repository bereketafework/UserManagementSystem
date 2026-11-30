<script setup lang="ts">
import { useIsFetching, useIsMutating } from "@tanstack/vue-query";
import { refDebounced } from "@vueuse/core";
import { computed, onBeforeUnmount, ref } from "vue";
import { useRouter } from "vue-router";

const router = useRouter();
const navigating = ref(false);
const stopBefore = router.beforeEach(() => {
  navigating.value = true;
});
const stopAfter = router.afterEach(() => {
  navigating.value = false;
});
const stopError = router.onError(() => {
  navigating.value = false;
});
onBeforeUnmount(() => {
  stopBefore();
  stopAfter();
  stopError();
});

const fetching = useIsFetching();
const mutating = useIsMutating();

const busy = computed(() => navigating.value || fetching.value > 0 || mutating.value > 0);
// Skip the bar entirely for very fast requests, so it never flickers.
const visible = refDebounced(busy, 120);
</script>

<template>
  <div
    class="pointer-events-none fixed inset-x-0 top-0 z-[60] h-0.5 overflow-hidden"
    role="progressbar"
    aria-label="Loading"
    :aria-hidden="!(busy && visible)"
  >
    <div
      v-show="busy && visible"
      class="h-full w-1/3 animate-indeterminate rounded-full bg-gradient-to-r from-transparent via-primary to-transparent"
    />
  </div>
</template>
