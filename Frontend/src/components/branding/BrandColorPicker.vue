<script setup lang="ts">
import { Check, Info } from "@lucide/vue";
import { computed, ref, watch } from "vue";

import { Input, Tooltip } from "@/components/ui";
import { isHexColor } from "@/lib/theme/color";
import { brandPalette, COLOR_PRESETS } from "@/lib/theme/branding";
import { cn } from "@/lib/utils";

defineProps<{ invalid?: boolean; describedBy?: string; id?: string }>();
const model = defineModel<string | undefined>();

// Free-typed hex text; only valid colours are pushed to the model.
const text = ref(model.value ?? "");
watch(model, (value) => {
  if ((value ?? "").toLowerCase() !== text.value.toLowerCase()) text.value = value ?? "";
});
function onText(value: string | undefined): void {
  const raw = (value ?? "").trim();
  const hex = raw.startsWith("#") ? raw : `#${raw}`;
  text.value = raw;
  model.value = isHexColor(hex) ? hex.toLowerCase() : raw;
}

const isPreset = computed(() =>
  COLOR_PRESETS.some((p) => p.value.toLowerCase() === model.value?.toLowerCase()),
);
const adjusted = computed(() =>
  isHexColor(model.value) ? brandPalette(model.value).adjusted : { light: false, dark: false },
);
</script>

<template>
  <div class="grid gap-3">
    <div class="flex flex-wrap gap-2" role="radiogroup" aria-label="Preset colours">
      <Tooltip v-for="preset in COLOR_PRESETS" :key="preset.value" :content="preset.name">
        <button
          type="button"
          role="radio"
          :aria-checked="model?.toLowerCase() === preset.value"
          :aria-label="preset.name"
          :style="{ backgroundColor: preset.value }"
          :class="
            cn(
              'flex size-8 cursor-pointer items-center justify-center rounded-full text-white shadow-sm ring-offset-2 ring-offset-background transition-transform outline-none hover:scale-110 focus-visible:ring-2 focus-visible:ring-ring',
              model?.toLowerCase() === preset.value && 'ring-2 ring-foreground/70',
            )
          "
          @click="model = preset.value"
        >
          <Check v-if="model?.toLowerCase() === preset.value" class="size-4" stroke-width="3" />
        </button>
      </Tooltip>
    </div>

    <div class="flex items-center gap-2">
      <label
        :class="
          cn(
            'relative flex size-9 shrink-0 cursor-pointer overflow-hidden rounded-md border shadow-xs',
            !isPreset && 'ring-2 ring-primary ring-offset-2 ring-offset-background',
          )
        "
        :style="{ backgroundColor: isHexColor(model) ? model : 'transparent' }"
        title="Pick a custom colour"
      >
        <input
          type="color"
          class="absolute inset-0 size-full cursor-pointer opacity-0"
          :value="isHexColor(model) ? model : '#4f46e5'"
          aria-label="Custom colour"
          @input="model = ($event.target as HTMLInputElement).value.toLowerCase()"
        />
      </label>
      <Input
        :id="id"
        :model-value="text"
        :invalid="invalid"
        :aria-describedby="describedBy"
        class="w-32 font-mono uppercase"
        maxlength="7"
        spellcheck="false"
        placeholder="#4F46E5"
        @update:model-value="onText"
      />
      <span class="text-xs text-muted-foreground">Custom</span>
    </div>

    <p
      v-if="adjusted.light || adjusted.dark"
      class="flex items-start gap-1.5 text-xs leading-snug text-muted-foreground"
    >
      <Info class="mt-px size-3.5 shrink-0" />
      This colour is adjusted slightly
      {{
        adjusted.light && adjusted.dark
          ? "in light and dark mode"
          : adjusted.light
            ? "in light mode"
            : "in dark mode"
      }}
      so text and icons stay readable.
    </p>
  </div>
</template>
