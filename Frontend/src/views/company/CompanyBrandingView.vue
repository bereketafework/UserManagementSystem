<script setup lang="ts">
import {
  Building2,
  Check,
  LifeBuoy,
  Monitor,
  Moon,
  Paintbrush,
  RefreshCw,
  RotateCcw,
  Sun,
  TriangleAlert,
} from "@lucide/vue";
import { toTypedSchema } from "@vee-validate/zod";
import { useForm } from "vee-validate";
import { computed, ref, watch } from "vue";
import { onBeforeRouteLeave } from "vue-router";
import { toast } from "vue-sonner";
import { z } from "zod";

import BrandColorPicker from "@/components/branding/BrandColorPicker.vue";
import BrandPreview from "@/components/branding/BrandPreview.vue";
import LogoUploader from "@/components/branding/LogoUploader.vue";
import OptionCards from "@/components/branding/OptionCards.vue";
import ConfirmDialog from "@/components/shared/ConfirmDialog.vue";
import EmptyState from "@/components/shared/EmptyState.vue";
import PageHeader from "@/components/shared/PageHeader.vue";
import {
  Badge,
  Button,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
  FormField,
  Input,
  Skeleton,
} from "@/components/ui";
import Textarea from "@/components/ui/textarea/Textarea.vue";
import {
  useCompanyBrandingQuery,
  useResetBranding,
  useUpdateBranding,
} from "@/composables/useBranding";
import { getErrorMessage } from "@/lib/api/errors";
import { formatDateTime } from "@/lib/format";
import { applyServerErrors, lazyValidation } from "@/lib/forms";
import { DEFAULT_BRANDING, FONT_STACKS, RADIUS, settingsOf } from "@/lib/theme/branding";
import { cn } from "@/lib/utils";
import type {
  BrandFontFamily,
  CompanyBranding,
  CompanyBrandingSettings,
  CompanyThemeMode,
  CornerRadius,
  SidebarStyle,
  UiDensity,
} from "@/types/api";

const { data: branding, isPending, isError, error, refetch } = useCompanyBrandingQuery();
const update = useUpdateBranding();
const resetBranding = useResetBranding();
const resetting = computed(() => resetBranding.isPending.value);

// Options ------------------------------------------------------------------------
const sidebarOptions = [
  { value: "Default", label: "Neutral", description: "Calm grey sidebar" },
  { value: "Tinted", label: "Tinted", description: "A soft wash of your colour" },
  { value: "Brand", label: "Brand", description: "Bold, in your colour" },
] as const satisfies readonly { value: SidebarStyle; label: string; description: string }[];

const radiusOptions = [
  { value: "Sharp", label: "Sharp" },
  { value: "Small", label: "Subtle" },
  { value: "Medium", label: "Rounded" },
  { value: "Large", label: "Soft" },
] as const satisfies readonly { value: CornerRadius; label: string }[];

const fontOptions = [
  { value: "Inter", label: "Inter", description: "Modern default" },
  { value: "System", label: "System", description: "Native to each device" },
  { value: "Serif", label: "Serif", description: "Classic, editorial" },
  { value: "Rounded", label: "Rounded", description: "Friendly, soft" },
] as const satisfies readonly { value: BrandFontFamily; label: string; description: string }[];

const densityOptions = [
  { value: "Comfortable", label: "Comfortable", description: "Roomy spacing" },
  { value: "Compact", label: "Compact", description: "Fits more on screen" },
] as const satisfies readonly { value: UiDensity; label: string; description: string }[];

const modeOptions = [
  { value: "System", label: "Match device", description: "Follows each person's OS" },
  { value: "Light", label: "Light", description: "Always light" },
  { value: "Dark", label: "Dark", description: "Always dark" },
] as const satisfies readonly { value: CompanyThemeMode; label: string; description: string }[];

const modeIcons = { System: Monitor, Light: Sun, Dark: Moon } as const;

// Form ---------------------------------------------------------------------------
const text = (max: number, label: string) =>
  z.string().trim().max(max, `${label} cannot exceed ${max} characters.`);

const schema = z.object({
  displayName: text(100, "Display name"),
  tagline: text(160, "Tagline"),
  welcomeMessage: text(500, "Welcome message"),
  primaryColor: z
    .string()
    .trim()
    .regex(/^#[0-9a-fA-F]{6}$/, "Use a hex colour like #4F46E5."),
  sidebarStyle: z.enum(["Default", "Tinted", "Brand"]),
  cornerRadius: z.enum(["Sharp", "Small", "Medium", "Large"]),
  fontFamily: z.enum(["Inter", "System", "Serif", "Rounded"]),
  density: z.enum(["Comfortable", "Compact"]),
  defaultThemeMode: z.enum(["System", "Light", "Dark"]),
  supportEmail: text(256, "Support email").refine(
    (v) => !v || /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v),
    "Enter a valid email address.",
  ),
  supportUrl: text(500, "Help center URL").refine((v) => {
    if (!v) return true;
    try {
      const url = new URL(v);
      return url.protocol === "https:" || url.protocol === "http:";
    } catch {
      return false;
    }
  }, "Enter a full link starting with https://"),
});
type FormValues = z.input<typeof schema>;

const toForm = (s: CompanyBrandingSettings): FormValues => ({
  displayName: s.displayName ?? "",
  tagline: s.tagline ?? "",
  welcomeMessage: s.welcomeMessage ?? "",
  primaryColor: s.primaryColor,
  sidebarStyle: s.sidebarStyle,
  cornerRadius: s.cornerRadius,
  fontFamily: s.fontFamily,
  density: s.density,
  defaultThemeMode: s.defaultThemeMode,
  supportEmail: s.supportEmail ?? "",
  supportUrl: s.supportUrl ?? "",
});

const blankToNull = (v: string | undefined) => (v?.trim() ? v.trim() : null);
const toSettings = (v: FormValues): CompanyBrandingSettings => ({
  displayName: blankToNull(v.displayName),
  tagline: blankToNull(v.tagline),
  welcomeMessage: blankToNull(v.welcomeMessage),
  primaryColor: (v.primaryColor ?? DEFAULT_BRANDING.primaryColor).toLowerCase(),
  sidebarStyle: v.sidebarStyle ?? DEFAULT_BRANDING.sidebarStyle,
  cornerRadius: v.cornerRadius ?? DEFAULT_BRANDING.cornerRadius,
  fontFamily: v.fontFamily ?? DEFAULT_BRANDING.fontFamily,
  density: v.density ?? DEFAULT_BRANDING.density,
  defaultThemeMode: v.defaultThemeMode ?? DEFAULT_BRANDING.defaultThemeMode,
  supportEmail: blankToNull(v.supportEmail),
  supportUrl: blankToNull(v.supportUrl),
});

const { defineField, handleSubmit, errors, values, meta, resetForm, setFieldError, isSubmitting } =
  useForm({
    validationSchema: toTypedSchema(schema),
    initialValues: toForm(DEFAULT_BRANDING),
  });

const [displayName, displayNameAttrs] = defineField("displayName", lazyValidation);
const [tagline, taglineAttrs] = defineField("tagline", lazyValidation);
const [welcomeMessage, welcomeAttrs] = defineField("welcomeMessage", lazyValidation);
const [primaryColor] = defineField("primaryColor");
const [sidebarStyle] = defineField("sidebarStyle");
const [cornerRadius] = defineField("cornerRadius");
const [fontFamily] = defineField("fontFamily");
const [density] = defineField("density");
const [defaultThemeMode] = defineField("defaultThemeMode");
const [supportEmail, supportEmailAttrs] = defineField("supportEmail", lazyValidation);
const [supportUrl, supportUrlAttrs] = defineField("supportUrl", lazyValidation);

// Load the saved settings once; later refetches (e.g. after a logo upload) must not
// overwrite edits in progress.
const loaded = ref(false);
function load(source: CompanyBranding): void {
  resetForm({ values: toForm(settingsOf(source)) });
  loaded.value = true;
}
watch(
  branding,
  (value) => {
    if (value && (!loaded.value || !meta.value.dirty)) load(value);
  },
  { immediate: true },
);

const draft = computed(() => toSettings(values as FormValues));
const dirty = computed(() => loaded.value && meta.value.dirty);
const companyName = computed(() => branding.value?.companyName ?? "");

const save = handleSubmit(async (formValues) => {
  try {
    const saved = await update.mutateAsync(toSettings(formValues));
    load(saved);
    toast.success("Branding saved", {
      description: "Everyone in the workspace now sees the updated look.",
    });
  } catch (err) {
    if (
      !applyServerErrors(err, setFieldError, [
        "displayName",
        "tagline",
        "welcomeMessage",
        "primaryColor",
        "supportEmail",
        "supportUrl",
      ])
    ) {
      toast.error("Couldn't save branding", { description: getErrorMessage(err) });
    }
  }
});

function discard(): void {
  if (branding.value) load(branding.value);
}

const confirmReset = ref(false);
async function resetToDefaults(): Promise<void> {
  try {
    const saved = await resetBranding.mutateAsync();
    load(saved);
    confirmReset.value = false;
    toast.success("Branding reset", { description: "The workspace is back to the default look." });
  } catch (err) {
    toast.error("Couldn't reset branding", { description: getErrorMessage(err) });
  }
}

onBeforeRouteLeave(() =>
  dirty.value ? window.confirm("You have unsaved branding changes. Leave without saving?") : true,
);
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeader
      title="Branding"
      :description="
        companyName
          ? `Make the workspace feel like ${companyName}. Changes apply to everyone who signs in.`
          : 'Make the workspace feel like your company.'
      "
    >
      <template #actions>
        <Badge v-if="branding && !branding.isCustomized" variant="secondary">Using defaults</Badge>
        <span v-else-if="branding?.updatedAt" class="text-xs text-muted-foreground">
          Last saved {{ formatDateTime(branding.updatedAt) }}
        </span>
        <Button
          variant="outline"
          :disabled="!branding?.isCustomized || resetting"
          @click="confirmReset = true"
        >
          <RotateCcw /> Reset to defaults
        </Button>
      </template>
    </PageHeader>

    <!-- Loading / error -->
    <div v-if="isPending" class="grid gap-6 lg:grid-cols-[minmax(0,1fr)_minmax(0,420px)]">
      <div class="grid gap-6">
        <Skeleton v-for="i in 3" :key="i" class="h-64 rounded-xl" />
      </div>
      <Skeleton class="h-[440px] rounded-xl" />
    </div>
    <Card v-else-if="isError || !branding">
      <EmptyState
        :icon="TriangleAlert"
        tone="destructive"
        title="Couldn't load branding"
        :description="getErrorMessage(error)"
      >
        <Button variant="outline" size="sm" @click="refetch()"><RefreshCw /> Try again</Button>
      </EmptyState>
    </Card>

    <div
      v-else
      class="grid grid-cols-1 items-start gap-6 lg:grid-cols-[minmax(0,1fr)_minmax(0,420px)]"
    >
      <form id="branding-form" class="grid grid-cols-1 gap-6" novalidate @submit="save">
        <!-- Identity -->
        <Card>
          <CardHeader>
            <CardTitle class="flex items-center gap-2"
              ><Building2 class="size-4" /> Identity</CardTitle
            >
            <CardDescription
              >Your logo, name and the message people see on the overview.</CardDescription
            >
          </CardHeader>
          <CardContent class="grid gap-5">
            <LogoUploader :logo="branding.logo" :name="draft.displayName || companyName" />

            <div class="grid gap-4 sm:grid-cols-2">
              <FormField
                v-slot="{ id, invalid, describedBy }"
                label="Display name"
                optional
                :error="errors.displayName"
                :hint="`Shown in the sidebar and tab title. People still sign in with “${companyName}”.`"
              >
                <Input
                  :id="id"
                  v-model="displayName"
                  v-bind="displayNameAttrs"
                  :invalid="invalid"
                  :aria-describedby="describedBy"
                  :placeholder="companyName"
                  maxlength="100"
                />
              </FormField>
              <FormField
                v-slot="{ id, invalid, describedBy }"
                label="Tagline"
                optional
                :error="errors.tagline"
                hint="A short line under your name."
              >
                <Input
                  :id="id"
                  v-model="tagline"
                  v-bind="taglineAttrs"
                  :invalid="invalid"
                  :aria-describedby="describedBy"
                  placeholder="People-first since 2012"
                  maxlength="160"
                />
              </FormField>
            </div>

            <FormField label="Welcome message" optional :error="errors.welcomeMessage">
              <template #aside>
                <span class="text-xs text-muted-foreground tabular">
                  {{ (welcomeMessage ?? "").length }}/500
                </span>
              </template>
              <template #default="{ id, invalid, describedBy }">
                <Textarea
                  :id="id"
                  v-model="welcomeMessage"
                  v-bind="welcomeAttrs"
                  :invalid="invalid"
                  :aria-describedby="describedBy"
                  rows="3"
                  maxlength="500"
                  placeholder="Welcome to the team! Find everyone here, and reach out to IT if you need access to anything."
                />
              </template>
            </FormField>
          </CardContent>
        </Card>

        <!-- Theme -->
        <Card>
          <CardHeader>
            <CardTitle class="flex items-center gap-2"
              ><Paintbrush class="size-4" /> Theme</CardTitle
            >
            <CardDescription
              >Colours, shape and typography for the whole workspace.</CardDescription
            >
          </CardHeader>
          <CardContent class="grid gap-6">
            <FormField
              v-slot="{ id, invalid, describedBy }"
              label="Brand colour"
              :error="errors.primaryColor"
            >
              <BrandColorPicker
                :id="id"
                v-model="primaryColor"
                :invalid="invalid"
                :described-by="describedBy"
              />
            </FormField>

            <FormField label="Sidebar style">
              <OptionCards
                v-model="sidebarStyle"
                :options="sidebarOptions"
                label="Sidebar style"
                :columns="3"
              >
                <template #visual="{ option }">
                  <span class="flex h-12 overflow-hidden rounded-md border">
                    <span
                      :class="
                        cn(
                          'w-1/3 border-r',
                          option.value === 'Default' && 'bg-muted',
                          option.value === 'Tinted' && 'bg-primary/10',
                          option.value === 'Brand' && 'bg-primary',
                        )
                      "
                    />
                    <span class="flex-1 bg-background" />
                  </span>
                </template>
              </OptionCards>
            </FormField>

            <FormField label="Corners">
              <OptionCards v-model="cornerRadius" :options="radiusOptions" label="Corner style">
                <template #visual="{ option }">
                  <span class="flex h-10 items-end justify-start">
                    <span
                      class="size-8 border-t-2 border-l-2 border-primary/70"
                      :style="{ borderTopLeftRadius: `calc(${RADIUS[option.value]} * 2)` }"
                    />
                  </span>
                </template>
              </OptionCards>
            </FormField>

            <FormField label="Font">
              <OptionCards v-model="fontFamily" :options="fontOptions" label="Font">
                <template #visual="{ option }">
                  <span
                    class="text-2xl leading-none"
                    :style="{ fontFamily: FONT_STACKS[option.value] }"
                    >Aa</span
                  >
                </template>
              </OptionCards>
            </FormField>

            <div class="grid gap-6">
              <FormField label="Density">
                <OptionCards
                  v-model="density"
                  :options="densityOptions"
                  label="Density"
                  :columns="2"
                />
              </FormField>
              <FormField
                label="Default appearance"
                hint="People can still choose their own in Settings → Appearance."
              >
                <OptionCards
                  v-model="defaultThemeMode"
                  :options="modeOptions"
                  label="Default appearance"
                  :columns="3"
                >
                  <template #visual="{ option }">
                    <component :is="modeIcons[option.value]" class="size-4 text-muted-foreground" />
                  </template>
                </OptionCards>
              </FormField>
            </div>
          </CardContent>
        </Card>

        <!-- Support -->
        <Card>
          <CardHeader>
            <CardTitle class="flex items-center gap-2"
              ><LifeBuoy class="size-4" /> Help &amp; support</CardTitle
            >
            <CardDescription
              >Added to everyone's account menu so people know where to get help.</CardDescription
            >
          </CardHeader>
          <CardContent class="grid gap-4 sm:grid-cols-2">
            <FormField
              v-slot="{ id, invalid, describedBy }"
              label="Support email"
              optional
              :error="errors.supportEmail"
              hint="Appears as “Contact support” in the account menu."
            >
              <Input
                :id="id"
                v-model="supportEmail"
                v-bind="supportEmailAttrs"
                :invalid="invalid"
                :aria-describedby="describedBy"
                type="email"
                placeholder="it@company.com"
              />
            </FormField>
            <FormField
              id="branding-support-url"
              label="Help center link"
              optional
              :error="errors.supportUrl"
              hint="Appears as “Help center” in the account menu."
            >
              <Input
                id="branding-support-url"
                v-model="supportUrl"
                v-bind="supportUrlAttrs"
                :invalid="!!errors.supportUrl"
                :aria-describedby="
                  errors.supportUrl ? 'branding-support-url-error' : 'branding-support-url-hint'
                "
                type="url"
                placeholder="https://help.company.com"
              />
            </FormField>
          </CardContent>
        </Card>
      </form>

      <aside class="grid gap-3 lg:sticky lg:top-24">
        <BrandPreview
          :settings="draft"
          :company-name="companyName"
          :logo-url="branding?.logo?.dataUrl ?? null"
        />
        <p class="text-xs leading-relaxed text-muted-foreground">
          The preview updates as you edit. Your changes go live for everyone, on every device, as
          soon as you save.
        </p>
      </aside>
    </div>

    <!-- Unsaved changes -->
    <Transition
      enter-active-class="transition duration-200 ease-out"
      enter-from-class="translate-y-4 opacity-0"
      leave-active-class="transition duration-150 ease-in"
      leave-to-class="translate-y-4 opacity-0"
    >
      <div
        v-if="dirty"
        class="sticky bottom-4 z-30 mx-auto flex w-full max-w-xl items-center gap-3 rounded-xl border bg-popover/95 p-2.5 pl-4 shadow-xl backdrop-blur"
        role="status"
      >
        <span class="size-2 shrink-0 animate-pulse rounded-full bg-warning" aria-hidden="true" />
        <span class="flex-1 text-sm font-medium">You have unsaved changes</span>
        <Button variant="ghost" size="sm" :disabled="isSubmitting" @click="discard">Discard</Button>
        <Button size="sm" type="submit" form="branding-form" :loading="isSubmitting">
          <Check v-if="!isSubmitting" /> Save changes
        </Button>
      </div>
    </Transition>

    <ConfirmDialog
      v-model:open="confirmReset"
      title="Reset branding to defaults?"
      description="This removes your logo and restores the default colours, fonts and messages for everyone in the workspace."
      confirm-text="Reset branding"
      tone="destructive"
      :loading="resetting"
      @confirm="resetToDefaults"
    />
  </div>
</template>
