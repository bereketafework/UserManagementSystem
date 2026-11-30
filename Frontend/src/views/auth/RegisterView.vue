<script setup lang="ts">
import { ArrowLeft, ArrowRight, Building2, Check, Inbox, KeyRound, UserPlus } from "@lucide/vue";
import { toTypedSchema } from "@vee-validate/zod";
import { useForm } from "vee-validate";
import { computed, ref } from "vue";
import { useRouter } from "vue-router";
import { z } from "zod";

import {
  Alert,
  Button,
  FormField,
  Input,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui";
import AuthLayout from "@/layouts/AuthLayout.vue";
import { companyApi } from "@/lib/api/services";
import { getErrorMessage } from "@/lib/api/errors";
import { applyServerErrors, lazyValidation } from "@/lib/forms";
import { cn } from "@/lib/utils";
import { companyNameField, emailField } from "@/lib/validation";
import { useSessionStore } from "@/stores/session";
import { useWorkspaceStore } from "@/stores/workspaces";
import type { RegisterCompanyResponse } from "@/types/api";

const router = useRouter();
const session = useSessionStore();
const workspaces = useWorkspaceStore();

const locales = [
  { value: "en-US", label: "English (United States)" },
  { value: "en-GB", label: "English (United Kingdom)" },
  { value: "am-ET", label: "Amharic (Ethiopia)" },
  { value: "fr-FR", label: "French (France)" },
  { value: "ar-SA", label: "Arabic (Saudi Arabia)" },
];

const step = ref<1 | 2>(1);
const registered = ref<RegisterCompanyResponse | null>(null);
const formError = ref("");

const { defineField, handleSubmit, errors, isSubmitting, setFieldError, validateField, values } =
  useForm({
    validationSchema: toTypedSchema(
      z.object({
        companyName: companyNameField,
        companyEmail: emailField("Company email"),
        adminFullName: z.string().trim().max(200, "Full name cannot exceed 200 characters."),
        defaultLocale: z.string(),
      }),
    ),
    initialValues: { companyName: "", companyEmail: "", adminFullName: "", defaultLocale: "en-US" },
  });

const [companyName, companyNameAttrs] = defineField("companyName", lazyValidation);
const [companyEmail, companyEmailAttrs] = defineField("companyEmail", lazyValidation);
const [adminFullName, adminFullNameAttrs] = defineField("adminFullName", lazyValidation);
const [defaultLocale] = defineField("defaultLocale");

const steps = [
  { n: 1, label: "Company" },
  { n: 2, label: "Administrator" },
] as const;

async function next(): Promise<void> {
  const [name, mail] = await Promise.all([
    validateField("companyName"),
    validateField("companyEmail"),
  ]);
  if (name.valid && mail.valid) step.value = 2;
}

const submit = handleSubmit(async (form) => {
  formError.value = "";
  try {
    const result = await companyApi.register({
      companyName: form.companyName,
      companyEmail: form.companyEmail,
      adminFullName: form.adminFullName || null,
      defaultLocale: form.defaultLocale || null,
    });
    workspaces.remember({ companyName: result.companyName }, result.adminEmail);
    registered.value = result;
  } catch (error) {
    const placed = applyServerErrors(error, setFieldError, [
      "companyName",
      "companyEmail",
      "adminFullName",
      "defaultLocale",
    ]);
    if (placed && (errors.value.companyName || errors.value.companyEmail)) step.value = 1;
    if (!placed) formError.value = getErrorMessage(error, "Registration failed. Please try again.");
  }
});

const localeLabel = computed(
  () => locales.find((l) => l.value === values.defaultLocale)?.label ?? values.defaultLocale,
);

function setPassword(): void {
  if (!registered.value) return;
  session.pendingSetup = {
    workspace: { companyName: registered.value.companyName },
    email: registered.value.adminEmail,
    oneTimePassword: "",
  };
  void router.push({ name: "set-password" });
}
</script>

<template>
  <AuthLayout>
    <template #header-action>
      <span class="hidden text-muted-foreground sm:inline">Already registered?</span>
      <RouterLink :to="{ name: 'login' }" class="font-medium text-primary hover:underline">
        Sign in
      </RouterLink>
    </template>

    <!-- Success -->
    <section v-if="registered" class="grid gap-7">
      <div class="grid gap-4">
        <span class="relative flex size-12 items-center justify-center">
          <span
            class="absolute inset-0 animate-ping rounded-full bg-success/20 [animation-iteration-count:2]"
          />
          <span
            class="relative flex size-12 items-center justify-center rounded-full bg-success text-white shadow-lg shadow-success/30"
          >
            <Check class="size-6" stroke-width="3" />
          </span>
        </span>
        <div class="grid gap-2">
          <h1 class="text-2xl font-semibold tracking-tight">Your workspace is ready</h1>
          <p class="text-sm text-muted-foreground">
            We sent a one-time password to
            <span class="font-medium text-foreground">{{ registered.adminEmail }}</span>.
          </p>
        </div>
      </div>

      <dl class="grid gap-px overflow-hidden rounded-xl border bg-border text-sm">
        <div class="flex justify-between gap-4 bg-card px-4 py-3">
          <dt class="text-muted-foreground">Workspace</dt>
          <dd class="truncate font-medium">{{ registered.companyName }}</dd>
        </div>
        <div class="flex justify-between gap-4 bg-card px-4 py-3">
          <dt class="text-muted-foreground">Administrator</dt>
          <dd class="truncate font-medium">{{ registered.adminEmail }}</dd>
        </div>
        <div class="flex justify-between gap-4 bg-card px-4 py-3">
          <dt class="text-muted-foreground">Language</dt>
          <dd class="truncate font-medium">{{ localeLabel }}</dd>
        </div>
      </dl>

      <ol class="grid gap-4">
        <li class="flex gap-3">
          <span
            class="flex size-7 shrink-0 items-center justify-center rounded-full bg-primary/10 text-primary"
            ><Inbox class="size-3.5"
          /></span>
          <span class="grid gap-0.5 text-sm"
            ><span class="font-medium">Check your inbox</span
            ><span class="text-muted-foreground"
              >Copy the one-time password from the email.</span
            ></span
          >
        </li>
        <li class="flex gap-3">
          <span
            class="flex size-7 shrink-0 items-center justify-center rounded-full bg-primary/10 text-primary"
            ><KeyRound class="size-3.5"
          /></span>
          <span class="grid gap-0.5 text-sm"
            ><span class="font-medium">Choose your password</span
            ><span class="text-muted-foreground"
              >Use it once to set a permanent password.</span
            ></span
          >
        </li>
        <li class="flex gap-3">
          <span
            class="flex size-7 shrink-0 items-center justify-center rounded-full bg-primary/10 text-primary"
            ><UserPlus class="size-3.5"
          /></span>
          <span class="grid gap-0.5 text-sm"
            ><span class="font-medium">Invite your team</span
            ><span class="text-muted-foreground"
              >Teammates sign in with your company name: {{ registered.companyName }}.</span
            ></span
          >
        </li>
      </ol>

      <Button size="lg" class="w-full" @click="setPassword">Set my password <ArrowRight /></Button>
    </section>

    <!-- Form -->
    <section v-else class="grid gap-7">
      <div class="grid gap-2">
        <h1 class="text-2xl font-semibold tracking-tight">Create your workspace</h1>
        <p class="text-sm text-muted-foreground">
          Set up an isolated, secure space for your company's users in under a minute.
        </p>
      </div>

      <!-- Stepper -->
      <ol class="flex items-center gap-3" aria-label="Progress">
        <template v-for="(s, i) in steps" :key="s.n">
          <li class="flex items-center gap-2" :aria-current="step === s.n ? 'step' : undefined">
            <span
              :class="
                cn(
                  'flex size-6 items-center justify-center rounded-full text-xs font-semibold transition-colors',
                  step > s.n
                    ? 'bg-primary text-primary-foreground'
                    : step === s.n
                      ? 'bg-primary/10 text-primary ring-1 ring-primary'
                      : 'bg-muted text-muted-foreground',
                )
              "
            >
              <Check v-if="step > s.n" class="size-3.5" stroke-width="3" />
              <template v-else>{{ s.n }}</template>
            </span>
            <span :class="cn('text-sm', step === s.n ? 'font-medium' : 'text-muted-foreground')">
              {{ s.label }}
            </span>
          </li>
          <li v-if="i < steps.length - 1" class="h-px flex-1 bg-border" aria-hidden="true">
            <div
              class="h-px bg-primary transition-all duration-300"
              :style="{ width: step > s.n ? '100%' : '0%' }"
            />
          </li>
        </template>
      </ol>

      <Alert v-if="formError" variant="destructive">{{ formError }}</Alert>

      <form class="grid gap-4" novalidate @submit="submit">
        <template v-if="step === 1">
          <FormField
            v-slot="{ id, invalid, describedBy }"
            label="Company name"
            :error="errors.companyName"
            hint="Your team will use this name to sign in."
          >
            <Input
              :id="id"
              v-model="companyName"
              v-bind="companyNameAttrs"
              :invalid="invalid"
              :aria-describedby="describedBy"
              autocomplete="organization"
              placeholder="Acme Inc."
            />
          </FormField>
          <FormField
            v-slot="{ id, invalid, describedBy }"
            label="Company email"
            :error="errors.companyEmail"
            hint="The administrator signs in with this email. We'll send the one-time password here."
          >
            <Input
              :id="id"
              v-model="companyEmail"
              v-bind="companyEmailAttrs"
              :invalid="invalid"
              :aria-describedby="describedBy"
              type="email"
              autocomplete="email"
              placeholder="admin@acme.com"
            />
          </FormField>
          <Button size="lg" class="mt-1 w-full" @click="next">Continue <ArrowRight /></Button>
        </template>

        <template v-else>
          <FormField
            v-slot="{ id, invalid, describedBy }"
            label="Administrator name"
            optional
            :error="errors.adminFullName"
            :hint="`Defaults to “${companyName || 'Company'} Admin”.`"
          >
            <Input
              :id="id"
              v-model="adminFullName"
              v-bind="adminFullNameAttrs"
              :invalid="invalid"
              :aria-describedby="describedBy"
              autocomplete="name"
              placeholder="Jane Cooper"
            />
          </FormField>
          <FormField v-slot="{ id }" label="Default language">
            <Select v-model="defaultLocale">
              <SelectTrigger :id="id"
                ><SelectValue placeholder="Choose a language"
              /></SelectTrigger>
              <SelectContent>
                <SelectItem v-for="locale in locales" :key="locale.value" :value="locale.value">
                  {{ locale.label }}
                </SelectItem>
              </SelectContent>
            </Select>
          </FormField>

          <div class="flex items-center gap-3 rounded-lg border bg-muted/40 p-3 text-sm">
            <Building2 class="size-4 shrink-0 text-muted-foreground" />
            <span class="min-w-0 truncate"
              ><span class="font-medium">{{ companyName }}</span> · {{ companyEmail }}</span
            >
          </div>

          <div class="mt-1 flex gap-2">
            <Button variant="outline" size="lg" :disabled="isSubmitting" @click="step = 1">
              <ArrowLeft /> Back
            </Button>
            <Button type="submit" size="lg" class="flex-1" :loading="isSubmitting">
              {{ isSubmitting ? "Creating workspace…" : "Create workspace" }}
            </Button>
          </div>
          <p
            v-if="isSubmitting"
            class="text-center text-xs text-muted-foreground"
            aria-live="polite"
          >
            Provisioning your company's database. This can take a few seconds.
          </p>
        </template>
      </form>
    </section>
  </AuthLayout>
</template>
