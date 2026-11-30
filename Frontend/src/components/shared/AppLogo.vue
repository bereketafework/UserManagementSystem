<script setup lang="ts">
import { useId, type HTMLAttributes } from "vue";

import { cn } from "@/lib/utils";

const props = withDefaults(
  defineProps<{ size?: number; withText?: boolean; class?: HTMLAttributes["class"] }>(),
  { size: 32, withText: false },
);

// Unique per instance: a shared gradient id breaks when the first copy is display:none.
const gradientId = `um-logo-${useId()}`;
</script>

<template>
  <span :class="cn('inline-flex items-center gap-2.5', props.class)">
    <svg
      :width="size"
      :height="size"
      viewBox="0 0 32 32"
      aria-hidden="true"
      class="shrink-0 drop-shadow-sm"
    >
      <defs>
        <linearGradient :id="gradientId" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0" stop-color="#6366f1" />
          <stop offset="1" stop-color="#7c3aed" />
        </linearGradient>
      </defs>
      <rect width="32" height="32" rx="8" :fill="`url(#${gradientId})`" />
      <circle cx="12.5" cy="12" r="3.5" fill="#fff" />
      <path
        d="M6.5 23c0-3.3 2.7-5.5 6-5.5s6 2.2 6 5.5"
        fill="none"
        stroke="#fff"
        stroke-width="2.4"
        stroke-linecap="round"
      />
      <circle cx="21.5" cy="13" r="2.8" fill="#fff" fill-opacity=".7" />
      <path
        d="M20 18.2c3.1-.4 6 1.6 6 4.8"
        fill="none"
        stroke="#fff"
        stroke-opacity=".7"
        stroke-width="2.2"
        stroke-linecap="round"
      />
    </svg>
    <span v-if="withText" class="text-[15px] font-semibold tracking-tight">User Management</span>
  </span>
</template>
