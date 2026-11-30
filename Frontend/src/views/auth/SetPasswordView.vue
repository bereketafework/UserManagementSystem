<script setup lang="ts">
import { ArrowLeft, KeyRound } from "@lucide/vue";
import { toTypedSchema } from "@vee-validate/zod";
import { useForm } from "vee-validate";
import { computed, onMounted, ref } from "vue";
import { useRoute, useRouter } from "vue-router";
import { toast } from "vue-sonner";
import { z } from "zod";

import CompanyMark from "@/components/shared/CompanyMark.vue";
import PasswordInput from "@/components/shared/PasswordInput.vue";
import PasswordStrength from "@/components/shared/PasswordStrength.vue";
import { Alert, Button, FormField, Input } from "@/components/ui";
import AuthLayout from "@/layouts/AuthLayout.vue";
import { getErrorMessage } from "@/lib/api/errors";
import { applyServerErrors, lazyValidation } from "@/lib/forms";
import {
  companyNameField,
  emailField,
  passwordChangeShape,
  refinePasswordChange,
} from "@/lib/validation";
import { useBrandingStore } from "@/stores/branding";
import { useSessionStore } from "@/stores/session";
import { useWorkspaceStore, type Workspace } from "@/stores/workspaces";

const route = useRoute();
const router = useRouter();
const session = useSessionStore();
const workspaces = useWorkspaceStore();
const branding = useBrandingStore();

const pending = session.pendingSetup;
const workspace = ref<Workspace | null>(pending?.workspace ?? null);
const formError = ref("");

const withCompany = toTypedSchema(
  refinePasswordChange(
    z.object({ company: companyNameField, email: emailField(), ...passwordChangeShape }),
  ),
);
const withoutCompany = toTypedSchema(
  refinePasswordChange(
    z.object({ company: z.string(), email: emailField(), ...passwordChangeShape }),
  ),
);

const { defineField, handleSubmit, errors, isSubmitting, setFieldError, setFieldValue } = useForm({
  validationSchema: computed(() => (workspace.value ? withoutCompany : withCompany)),
  initialValues: {
    company: "",
    email: pending?.email ?? (typeof route.query.email === "string" ? route.query.email : ""),
    currentPassword: pending?.oneTimePassword ?? "",
    newPassword: "",
    confirmPassword: "",
  },
});

const [company, companyAttrs] = defineField("company", lazyValidation);
const [email, emailAttrs] = defineField("email", lazyValidation);
const [currentPassword, currentAttrs] = defineField("currentPassword", lazyValidation);
const [newPassword, newAttrs] = defineField("newPassword", lazyValidation);
const [confirmPassword, confirmAttrs] = defineField("confirmPassword", lazyValidation);

onMounted(() => {
  if (workspace.value) return;
  const linked = typeof route.query.company === "string" ? route.query.company : "";
  const fallback = linked || workspaces.recent[0]?.companyName || "";
  if (fallback) workspace.value = workspaces.findByName(fallback) ?? { companyName: fallback };
});

function changeWorkspace(): void {
  setFieldValue("company", workspace.value?.companyName ?? "");
  workspace.value = null;
}

const submit = handleSubmit(async (values) => {
  formError.value = "";

  // The server checks the company name together with the email and password.
  const target: Workspace = workspace.value ?? { companyName: values.company };

  try {
    await session.changePassword(target, values.email, values.currentPassword, values.newPassword);
  } catch (error) {
    if (!applyServerErrors(error, setFieldError, ["email", "currentPassword", "newPassword"])) {
      formError.value = getErrorMessage(error, "Couldn't set your password.");
    }
    return;
  }

  // Sign straight in with the new password.
  try {
    const result = await session.signIn(target, values.email, values.newPassword);
    if (result.status === "signed-in") {
      toast.success("You're all set", {
        description: `Welcome to ${target.companyName}, ${result.fullName.split(" ")[0]}!`,
      });
      await router.replace({ name: "dashboard" });
      return;
    }
  } catch {
    // Fall through to the sign-in page.
  }
  toast.success("Password set", { description: "Sign in with your new password." });
  await router.replace({
    name: "login",
    query: { company: target.companyName, email: values.email },
  });
});
</script>

<template>
  <AuthLayout>
    <template #header-action>
      <RouterLink
        :to="{ name: 'login' }"
        class="inline-flex items-center gap-1.5 font-medium text-muted-foreground hover:text-foreground"
      >
        <ArrowLeft class="size-4" /> Back to sign in
      </RouterLink>
    </template>

    <section class="grid gap-7">
      <div class="grid gap-3">
        <span
          class="flex size-11 items-center justify-center rounded-xl bg-primary/10 text-primary"
        >
          <KeyRound class="size-5" />
        </span>
        <div class="grid gap-2">
          <h1 class="text-2xl font-semibold tracking-tight">Set your password</h1>
          <p class="text-sm text-muted-foreground">
            {{
              pending
                ? "Choose a permanent password to finish setting up your account."
                : "Use the one-time password from your invitation email, or your current password, to choose a new one."
            }}
          </p>
        </div>
      </div>

      <Alert v-if="formError" variant="destructive">{{ formError }}</Alert>

      <form class="grid gap-4" novalidate @submit="submit">
        <div
          v-if="workspace"
          class="flex items-center gap-3 rounded-xl border bg-muted/40 p-2.5 pr-3"
        >
          <CompanyMark
            :name="workspace.companyName"
            :logo-url="branding.cachedFor(workspace.companyName)?.logo?.dataUrl"
            size="lg"
          />
          <div class="grid min-w-0 flex-1 leading-tight">
            <span class="text-xs text-muted-foreground">Workspace</span>
            <span class="truncate text-sm font-semibold">{{ workspace.companyName }}</span>
          </div>
          <Button variant="ghost" size="sm" @click="changeWorkspace">Change</Button>
        </div>
        <FormField
          v-else
          v-slot="{ id, invalid, describedBy }"
          label="Company name"
          :error="errors.company"
        >
          <Input
            :id="id"
            v-model="company"
            v-bind="companyAttrs"
            :invalid="invalid"
            :aria-describedby="describedBy"
            autocomplete="organization"
            placeholder="Acme Inc."
          />
        </FormField>

        <FormField v-slot="{ id, invalid, describedBy }" label="Email" :error="errors.email">
          <Input
            :id="id"
            v-model="email"
            v-bind="emailAttrs"
            :invalid="invalid"
            :aria-describedby="describedBy"
            type="email"
            autocomplete="username"
            placeholder="you@company.com"
          />
        </FormField>

        <FormField
          v-slot="{ id, invalid, describedBy }"
          label="One-time or current password"
          :error="errors.currentPassword"
          hint="You'll find the one-time password in your invitation email."
        >
          <PasswordInput
            :id="id"
            v-model="currentPassword"
            v-bind="currentAttrs"
            :invalid="invalid"
            :aria-describedby="describedBy"
            autocomplete="one-time-code"
          />
        </FormField>

        <div class="my-1 h-px bg-border" />

        <FormField
          v-slot="{ id, invalid, describedBy }"
          label="New password"
          :error="errors.newPassword"
        >
          <PasswordInput
            :id="id"
            v-model="newPassword"
            v-bind="newAttrs"
            :invalid="invalid"
            :aria-describedby="describedBy"
            autocomplete="new-password"
          />
        </FormField>
        <PasswordStrength :value="newPassword" />

        <FormField
          v-slot="{ id, invalid, describedBy }"
          label="Confirm new password"
          :error="errors.confirmPassword"
        >
          <PasswordInput
            :id="id"
            v-model="confirmPassword"
            v-bind="confirmAttrs"
            :invalid="invalid"
            :aria-describedby="describedBy"
            autocomplete="new-password"
          />
        </FormField>

        <Button type="submit" size="lg" class="mt-1 w-full" :loading="isSubmitting">
          Set password &amp; sign in
        </Button>
      </form>
    </section>
  </AuthLayout>
</template>
