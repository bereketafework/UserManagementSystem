<script setup lang="ts">
import { TriangleAlert, Info } from "@lucide/vue";
import {
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogOverlay,
  AlertDialogPortal,
  AlertDialogRoot,
  AlertDialogTitle,
} from "reka-ui";

import { Button, buttonVariants } from "@/components/ui";
import { cn } from "@/lib/utils";

withDefaults(
  defineProps<{
    title: string;
    description?: string;
    confirmText?: string;
    cancelText?: string;
    tone?: "default" | "destructive";
    loading?: boolean;
  }>(),
  {
    description: "",
    confirmText: "Confirm",
    cancelText: "Cancel",
    tone: "default",
    loading: false,
  },
);
defineEmits<{ confirm: [] }>();

const open = defineModel<boolean>("open", { default: false });
</script>

<template>
  <AlertDialogRoot v-model:open="open">
    <AlertDialogPortal>
      <AlertDialogOverlay
        class="fixed inset-0 z-50 bg-black/45 backdrop-blur-[2px] data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-[state=open]:animate-in data-[state=open]:fade-in-0"
      />
      <AlertDialogContent
        class="fixed top-1/2 left-1/2 z-50 grid w-[calc(100%-2rem)] max-w-md -translate-x-1/2 -translate-y-1/2 gap-5 rounded-2xl border bg-popover p-6 shadow-2xl outline-none data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-[state=closed]:zoom-out-95 data-[state=open]:animate-in data-[state=open]:fade-in-0 data-[state=open]:zoom-in-95"
        @escape-key-down="loading && $event.preventDefault()"
      >
        <div class="flex gap-4">
          <span
            :class="
              cn(
                'flex size-10 shrink-0 items-center justify-center rounded-full',
                tone === 'destructive'
                  ? 'bg-destructive/10 text-destructive'
                  : 'bg-primary/10 text-primary',
              )
            "
          >
            <TriangleAlert v-if="tone === 'destructive'" class="size-5" />
            <Info v-else class="size-5" />
          </span>
          <div class="grid gap-1.5 pt-0.5">
            <AlertDialogTitle class="text-base font-semibold">{{ title }}</AlertDialogTitle>
            <AlertDialogDescription class="text-sm leading-relaxed text-muted-foreground">
              <slot>{{ description }}</slot>
            </AlertDialogDescription>
          </div>
        </div>
        <div class="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <AlertDialogCancel :class="buttonVariants({ variant: 'outline' })" :disabled="loading">
            {{ cancelText }}
          </AlertDialogCancel>
          <Button
            :variant="tone === 'destructive' ? 'destructive' : 'default'"
            :loading="loading"
            @click="$emit('confirm')"
          >
            {{ confirmText }}
          </Button>
        </div>
      </AlertDialogContent>
    </AlertDialogPortal>
  </AlertDialogRoot>
</template>
