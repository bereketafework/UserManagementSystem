<script setup lang="ts">
import { ArrowRight, X } from "@lucide/vue";
import { toTypedSchema } from "@vee-validate/zod";
import { useForm } from "vee-validate";
import { computed, nextTick, onMounted, ref } from "vue";
import { useRoute, useRouter } from "vue-router";
import { toast } from "vue-sonner";
import { z } from "zod";

import CompanyMark from "@/components/shared/CompanyMark.vue";
import PasswordInput from "@/components/shared/PasswordInput.vue";
import { Alert, Button, FormField, Input, Tooltip } from "@/components/ui";
import AuthLayout from "@/layouts/AuthLayout.vue";
import { getErrorMessage } from "@/lib/api/errors";
import { fromNow } from "@/lib/format";
import { lazyValidation } from "@/lib/forms";
import { companyNameField, emailField } from "@/lib/validation";
import { useBrandingStore } from "@/stores/branding";
import { useSessionStore } from "@/stores/session";
import { useWorkspaceStore, type Workspace } from "@/stores/workspaces";

const route = useRoute();
const router = useRouter();
const session = useSessionStore();
const workspaces = useWorkspaceStore();
const branding = useBrandingStore();
const cachedLogo = (companyName?: string | null) =>
  companyName ? (branding.cachedFor(companyName)?.logo?.dataUrl ?? null) : null;

const step = ref<"workspace" | "credentials">("workspace");
const workspace = ref<Workspace | null>(null);
const signInError = ref("");
const emailInput = ref<InstanceType<typeof Input> | null>(null);

const sessionEnded = computed(
  () => session.endReason === "expired" || session.endReason === "unauthorized",
);

// Step 1: company name (checked by the server together with the credentials, so
// sign-in never reveals which company names exist) -------------------------------
const {
  defineField: defineWorkspaceField,
  handleSubmit: handleWorkspaceSubmit,
  errors: workspaceErrors,
} = useForm({
  validationSchema: toTypedSchema(z.object({ company: companyNameField })),
  initialValues: { company: "" },
});
const [company, companyAttrs] = defineWorkspaceField("company", lazyValidation);

const continueWithCompany = handleWorkspaceSubmit((values) => {
  chooseWorkspace(workspaces.findByName(values.company) ?? { companyName: values.company });
});

// Step 2: credentials -----------------------------------------------------------
const { defineField, handleSubmit, errors, isSubmitting, resetForm } = useForm({
  validationSchema: toTypedSchema(
    z.object({
      email: emailField(),
      password: z
        .string({ required_error: "Password is required." })
        .min(1, "Password is required."),
    }),
  ),
});
const [email, emailAttrs] = defineField("email", lazyValidation);
const [password, passwordAttrs] = defineField("password", lazyValidation);

function chooseWorkspace(target: Workspace): void {
  workspace.value = { companyName: target.companyName };
  // Show the company's own look if this device has signed in to it before.
  branding.previewCompany(target.companyName);
  const remembered = workspaces.findByName(target.companyName);
  const queryEmail = typeof route.query.email === "string" ? route.query.email : "";
  resetForm({ values: { email: queryEmail || remembered?.lastEmail || "", password: "" } });
  signInError.value = "";
  step.value = "credentials";
  void nextTick(() => emailInput.value?.$el?.focus?.());
}

function switchWorkspace(): void {
  branding.clear();
  step.value = "workspace";
  signInError.value = "";
}

const signIn = handleSubmit(async (values) => {
  if (!workspace.value) return;
  signInError.value = "";
  try {
    const result = await session.signIn(workspace.value, values.email, values.password);
    if (result.status === "password-setup-required") {
      toast.info("Choose your password", {
        description: "You signed in with a one-time password. Set a permanent one to continue.",
      });
      await router.push({ name: "set-password" });
      return;
    }
    toast.success(`Welcome back, ${result.fullName.split(" ")[0]}`);
    const redirect = route.query.redirect;
    const safe =
      typeof redirect === "string" && redirect.startsWith("/") && !redirect.startsWith("//");
    await router.replace(safe ? redirect : { name: "dashboard" });
  } catch (error) {
    signInError.value = getErrorMessage(error, "Sign-in failed. Please try again.");
  }
});

function useOneTimePassword(): void {
  if (!workspace.value) return;
  session.pendingSetup = {
    workspace: workspace.value,
    email: email.value ?? "",
    oneTimePassword: "",
  };
  void router.push({ name: "set-password" });
}

// A shared sign-in link (?company=Acme) opens that workspace directly; otherwise
// returning users land straight on the credentials step for their last workspace.
onMounted(() => {
  const linked = typeof route.query.company === "string" ? route.query.company.trim() : "";
  if (linked) {
    chooseWorkspace(workspaces.findByName(linked) ?? { companyName: linked });
    return;
  }
  const last = workspaces.recent[0];
  if (last) chooseWorkspace(last);
});
</script>

<template>
  <AuthLayout>
    <template #header-action>
      <span class="hidden text-muted-foreground sm:inline">New here?</span>
      <RouterLink :to="{ name: 'register' }" class="font-medium text-primary hover:underline">
        Create a workspace
      </RouterLink>
    </template>

    <Transition
      mode="out-in"
      enter-active-class="transition duration-200 ease-out"
      enter-from-class="translate-x-3 opacity-0"
      leave-active-class="transition duration-150 ease-in"
      leave-to-class="-translate-x-3 opacity-0"
    >
      <!-- Step 1: workspace -->
      <section v-if="step === 'workspace'" key="workspace" class="grid gap-7">
        <div class="grid gap-2">
          <h1 class="text-2xl font-semibold tracking-tight">Sign in to your workspace</h1>
          <p class="text-sm text-muted-foreground">Enter your company's name to continue.</p>
        </div>

        <Alert v-if="sessionEnded" variant="warning"
          >Your session expired. Please sign in again.</Alert
        >

        <div v-if="workspaces.recent.length" class="grid gap-2.5">
          <p class="text-xs font-medium tracking-wider text-muted-foreground uppercase">
            Recent workspaces
          </p>
          <ul class="grid gap-2">
            <li v-for="ws in workspaces.recent" :key="ws.companyName" class="group relative">
              <button
                type="button"
                class="flex w-full cursor-pointer items-center gap-3 rounded-xl border bg-card p-3 pr-12 text-left shadow-xs transition-[border-color,box-shadow] outline-none hover:border-ring/50 hover:shadow-sm focus-visible:ring-[3px] focus-visible:ring-ring/30"
                @click="chooseWorkspace(ws)"
              >
                <CompanyMark
                  :name="ws.companyName"
                  :logo-url="cachedLogo(ws.companyName)"
                  size="lg"
                />
                <span class="grid min-w-0 flex-1">
                  <span class="truncate text-sm font-medium">{{ ws.companyName }}</span>
                  <span class="truncate text-xs text-muted-foreground">
                    {{ ws.lastEmail ?? `Used ${fromNow(new Date(ws.lastUsedAt).toISOString())}` }}
                  </span>
                </span>
                <ArrowRight
                  class="absolute right-4 size-4 text-muted-foreground transition-opacity group-hover:opacity-0"
                />
              </button>
              <Tooltip content="Forget this workspace" side="left">
                <button
                  type="button"
                  class="absolute top-1/2 right-2.5 flex size-7 -translate-y-1/2 cursor-pointer items-center justify-center rounded-md text-muted-foreground opacity-0 transition-opacity outline-none group-hover:opacity-100 hover:bg-accent hover:text-foreground focus-visible:opacity-100"
                  :aria-label="`Forget ${ws.companyName}`"
                  @click="(workspaces.forget(ws.companyName), branding.forget(ws.companyName))"
                >
                  <X class="size-4" />
                </button>
              </Tooltip>
            </li>
          </ul>
          <div class="relative mt-3 flex items-center gap-3 text-xs text-muted-foreground">
            <span class="h-px flex-1 bg-border" />
            or find another workspace
            <span class="h-px flex-1 bg-border" />
          </div>
        </div>

        <form class="grid gap-4" novalidate @submit="continueWithCompany">
          <FormField
            v-slot="{ id, invalid, describedBy }"
            label="Company name"
            :error="workspaceErrors.company"
            hint="The name your company registered with."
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
          <Button type="submit" size="lg" class="w-full"> Continue <ArrowRight /> </Button>
        </form>
      </section>

      <!-- Step 2: credentials -->
      <section v-else key="credentials" class="grid gap-7">
        <div class="flex items-center gap-3 rounded-xl border bg-muted/40 p-2.5 pr-3">
          <CompanyMark
            :name="branding.brandName ?? workspace?.companyName"
            :logo-url="cachedLogo(workspace?.companyName)"
            size="lg"
          />
          <div class="grid min-w-0 flex-1 leading-tight">
            <span class="text-xs text-muted-foreground">Signing in to</span>
            <span class="truncate text-sm font-semibold">
              {{ branding.brandName ?? workspace?.companyName }}
            </span>
          </div>
          <Button variant="ghost" size="sm" @click="switchWorkspace">Switch</Button>
        </div>

        <div class="grid gap-2">
          <h1 class="text-2xl font-semibold tracking-tight">Welcome back</h1>
          <p class="text-sm text-muted-foreground">Sign in with your work email and password.</p>
        </div>

        <Alert v-if="sessionEnded && !signInError" variant="warning">
          Your session expired. Please sign in again.
        </Alert>
        <Alert v-if="signInError" variant="destructive">{{ signInError }}</Alert>

        <form class="grid gap-4" novalidate @submit="signIn">
          <FormField v-slot="{ id, invalid, describedBy }" label="Email" :error="errors.email">
            <Input
              :id="id"
              ref="emailInput"
              v-model="email"
              v-bind="emailAttrs"
              :invalid="invalid"
              :aria-describedby="describedBy"
              type="email"
              autocomplete="username"
              placeholder="you@company.com"
            />
          </FormField>
          <FormField label="Password" :error="errors.password">
            <template #aside>
              <button
                type="button"
                class="cursor-pointer text-xs font-medium text-primary hover:underline"
                @click="useOneTimePassword"
              >
                Have a one-time password?
              </button>
            </template>
            <template #default="{ id, invalid, describedBy }">
              <PasswordInput
                :id="id"
                v-model="password"
                v-bind="passwordAttrs"
                :invalid="invalid"
                :aria-describedby="describedBy"
                autocomplete="current-password"
                placeholder="••••••••"
              />
            </template>
          </FormField>
          <Button type="submit" size="lg" class="mt-1 w-full" :loading="isSubmitting"
            >Sign in</Button
          >
        </form>

        <p class="text-center text-xs leading-relaxed text-muted-foreground">
          Invited by your admin? Sign in with the one-time password from your email. We'll ask you
          to choose your own password next.
        </p>
      </section>
    </Transition>
  </AuthLayout>
</template>
