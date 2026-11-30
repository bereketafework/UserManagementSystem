<script setup lang="ts">
import { ImageUp, LoaderCircle, Trash2 } from "@lucide/vue";
import { ref } from "vue";
import { toast } from "vue-sonner";

import CompanyMark from "@/components/shared/CompanyMark.vue";
import { Button } from "@/components/ui";
import { useRemoveLogo, useUploadLogo } from "@/composables/useBranding";
import { getErrorMessage } from "@/lib/api/errors";
import { cn } from "@/lib/utils";
import type { CompanyLogo } from "@/types/api";

defineProps<{ logo: CompanyLogo | null; name: string }>();

const MAX_BYTES = 512 * 1024;
const MAX_EDGE = 512;
const ACCEPT = ["image/png", "image/jpeg", "image/webp", "image/svg+xml"];

const upload = useUploadLogo();
const remove = useRemoveLogo();
const input = ref<HTMLInputElement | null>(null);
const dragging = ref(false);
const error = ref("");

function loadImage(file: Blob): Promise<HTMLImageElement> {
  return new Promise((resolve, reject) => {
    const url = URL.createObjectURL(file);
    const img = new Image();
    img.onload = () => {
      URL.revokeObjectURL(url);
      resolve(img);
    };
    img.onerror = () => {
      URL.revokeObjectURL(url);
      reject(new Error("That file isn't a readable image."));
    };
    img.src = url;
  });
}

/** Large raster logos are scaled down in the browser before upload. */
async function prepare(file: File): Promise<{ blob: Blob; name: string }> {
  if (file.type === "image/svg+xml") return { blob: file, name: file.name };

  const img = await loadImage(file);
  const scale = Math.min(1, MAX_EDGE / Math.max(img.naturalWidth, img.naturalHeight));
  if (scale === 1 && file.size <= MAX_BYTES) return { blob: file, name: file.name };

  const canvas = document.createElement("canvas");
  canvas.width = Math.max(1, Math.round(img.naturalWidth * scale));
  canvas.height = Math.max(1, Math.round(img.naturalHeight * scale));
  canvas.getContext("2d")!.drawImage(img, 0, 0, canvas.width, canvas.height);

  const encode = (type: string) =>
    new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, type, 0.92));
  const webp = await encode("image/webp");
  const blob = webp?.type === "image/webp" ? webp : await encode("image/png");
  if (!blob) throw new Error("Couldn't process that image.");
  const ext = blob.type === "image/webp" ? "webp" : "png";
  return { blob, name: file.name.replace(/\.[^.]+$/, "") + `.${ext}` };
}

async function handle(file: File | undefined): Promise<void> {
  error.value = "";
  if (!file) return;
  if (!ACCEPT.includes(file.type)) {
    error.value = "Use a PNG, JPG, WEBP or SVG image.";
    return;
  }
  try {
    const { blob, name } = await prepare(file);
    if (blob.size > MAX_BYTES) {
      error.value = "The logo must be 512 KB or smaller.";
      return;
    }
    await upload.mutateAsync({ file: blob, fileName: name });
    toast.success("Logo updated", {
      description: "Everyone in the workspace now sees the new logo.",
    });
  } catch (err) {
    error.value = getErrorMessage(err, "Couldn't upload the logo.");
  } finally {
    if (input.value) input.value.value = "";
  }
}

function onDrop(event: DragEvent): void {
  dragging.value = false;
  void handle(event.dataTransfer?.files?.[0]);
}

async function onRemove(): Promise<void> {
  error.value = "";
  try {
    await remove.mutateAsync();
    toast.success("Logo removed");
  } catch (err) {
    error.value = getErrorMessage(err, "Couldn't remove the logo.");
  }
}

const sizeLabel = (bytes: number) =>
  bytes < 1024 ? `${bytes} B` : `${(bytes / 1024).toFixed(bytes < 10_240 ? 1 : 0)} KB`;
</script>

<template>
  <div class="grid gap-2">
    <div class="flex flex-col gap-4 sm:flex-row sm:items-center">
      <div
        class="flex size-24 shrink-0 items-center justify-center rounded-xl border bg-[repeating-conic-gradient(var(--muted)_0%_25%,transparent_0%_50%)] bg-[length:16px_16px]"
      >
        <CompanyMark :name="name" :logo-url="logo?.dataUrl" size="xl" />
      </div>

      <button
        type="button"
        :class="
          cn(
            'flex min-h-24 flex-1 cursor-pointer flex-col items-center justify-center gap-1.5 rounded-xl border-2 border-dashed px-4 py-4 text-center transition-colors outline-none hover:border-ring/50 hover:bg-muted/40 focus-visible:ring-[3px] focus-visible:ring-ring/30',
            dragging && 'border-primary bg-primary/5',
            upload.isPending.value && 'pointer-events-none opacity-70',
          )
        "
        :aria-busy="upload.isPending.value"
        @click="input?.click()"
        @dragover.prevent="dragging = true"
        @dragleave.prevent="dragging = false"
        @drop.prevent="onDrop"
      >
        <LoaderCircle v-if="upload.isPending.value" class="size-5 animate-spin text-primary" />
        <ImageUp v-else class="size-5 text-muted-foreground" />
        <span class="text-sm font-medium">
          {{ upload.isPending.value ? "Uploading…" : "Drop a logo here or click to browse" }}
        </span>
        <span class="text-xs text-muted-foreground">
          PNG, JPG, WEBP or SVG · up to 512 KB · square logos look best
        </span>
      </button>
      <input
        ref="input"
        type="file"
        class="hidden"
        :accept="ACCEPT.join(',')"
        @change="handle(($event.target as HTMLInputElement).files?.[0])"
      />
    </div>

    <div class="flex min-h-8 items-center justify-between gap-3">
      <p v-if="error" role="alert" class="text-[13px] text-destructive">{{ error }}</p>
      <p v-else-if="logo" class="text-xs text-muted-foreground">
        Current logo ·
        {{ logo.contentType.replace("image/", "").replace("+xml", "").toUpperCase() }} ·
        {{ sizeLabel(logo.sizeBytes) }} · also used as the browser tab icon
      </p>
      <p v-else class="text-xs text-muted-foreground">
        Without a logo, your initials on the brand colour are shown.
      </p>
      <Button
        v-if="logo"
        variant="ghost"
        size="sm"
        class="text-destructive hover:text-destructive"
        :loading="remove.isPending.value"
        @click="onRemove"
      >
        <Trash2 /> Remove
      </Button>
    </div>
  </div>
</template>
