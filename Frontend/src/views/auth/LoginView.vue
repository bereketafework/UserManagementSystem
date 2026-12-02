<script setup lang="ts">
import { ArrowLeft, ArrowRight, LoaderCircle, X } from "@lucide/vue";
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
import { ApiError, getErrorMessage } from "@/lib/api/errors";
import { fromNow } from "@/lib/format";
import { lazyValidation } from "@/lib/forms";
import { emailField } from "@/lib/validation";
import { useBrandingStore } from "@/stores/branding";
import { useSessionStore, type SignInResult } from "@/stores/session";
import { useWorkspaceStore, type Workspace } from "@/stores/workspaces";

const route = useRoute();
const router = useRouter();
const session = useSessionStore();
const workspaces = useWorkspaceStore();
const branding = useBrandingStore();
const cachedLogo = (companyName?: string | null) =>
  companyName ? (branding.cachedFor(companyName)?.logo?.dataUrl ?? null) : null;

/**
 * credentials: email + password, optionally for a known workspace
 * recent:      pick one of the workspaces remembered on this device
 * select:      the account belongs to several workspaces, so pick one
 */
const step = ref<"credentials" | "recent" | "select">("credentials");
/** Sent as companyName when set; otherwise the server lists the account's workspaces. */
const target = ref<Workspace | null>(null);
const signInError = ref("");
const selecting = ref<string | null>(null);
const emailInput = ref<InstanceType<typeof Input> | null>(null);

const sessionEnded = computed(
  () => session.endReason === "expired" || session.endReason === "unauthorized",
);

// Credentials -------------------------------------------------------------------
const { defineField, handleSubmit, errors, isSubmitting, resetForm } = useForm({
  validationSchema: toTypedSchema(
    z.object({
      email: emailField(),
      password: z
        .string({ required_error: "Password is required." })
        .min(1, "Password is required."),
    }),
  ),
  initialValues: { email: "", password: "" },
});
const [email, emailAttrs] = defineField("email", lazyValidation);
const [password, passwordAttrs] = defineField("password", lazyValidation);

function chooseWorkspace(next: Workspace | null): void {
  target.value = next ? { companyName: next.companyName } : null;
  // Show the company's own look if this device has signed in to it before.
  if (next) branding.previewCompany(next.companyName);
  else branding.clear();
  const remembered = next ? workspaces.findByName(next.companyName) : undefined;
  const queryEmail = typeof route.query.email === "string" ? route.query.email : "";
  resetForm({
    values: { email: queryEmail || remembered?.lastEmail || email.value || "", password: "" },
  });
  signInError.value = "";
  step.value = "credentials";
  void nextTick(() => emailInput.value?.$el?.focus?.());
}

function changeWorkspace(): void {
  if (workspaces.recent.length) {
    signInError.value = "";
    step.value = "recent";
  } else {
    chooseWorkspace(null);
  }
}

async function finish(result: SignInResult): Promise<void> {
  if (result.status === "password-setup-required") {
    toast.info("Choose your password", {
      description: "You signed in with a one-time password. Set a permanent one to continue.",
    });
    await router.push({ name: "set-password" });
    return;
  }
  if (result.status === "workspace-selection-required") {
    branding.clear();
    signInError.value = "";
    step.value = "select";
    return;
  }
  toast.success(`Welcome back, ${result.fullName.split(" ")[0]}`, {
    description: `Signed in to ${result.companyName}.`,
  });
  const redirect = route.query.redirect;
  const safe =
    typeof redirect === "string" && redirect.startsWith("/") && !redirect.startsWith("//");
  await router.replace(safe ? redirect : { name: "dashboard" });
}

const signIn = handleSubmit(async (values) => {
  signInError.value = "";
  try {
    await finish(await session.signIn(values.email, values.password, target.value?.companyName));
  } catch (error) {
    signInError.value = getErrorMessage(error, "Sign-in failed. Please try again.");
  }
});

function useOneTimePassword(): void {
  session.pendingSetup = {
    email: email.value ?? "",
    oneTimePassword: "",
    companyName: target.value?.companyName ?? null,
  };
  void router.push({ name: "set-password" });
}

// Workspace selection (after the password check) ----------------------------------
// Workspaces used on this device first, most recent first.
const choices = computed(() =>
  (session.pendingSelection?.workspaces ?? [])
    .map((ws) => ({
      companyName: ws.companyName,
      lastUsedAt: workspaces.findByName(ws.companyName)?.lastUsedAt ?? null,
    }))
    .sort((a, b) => (b.lastUsedAt ?? 0) - (a.lastUsedAt ?? 0)),
);

async function pick(companyName: string): Promise<void> {
  if (selecting.value) return;
  selecting.value = companyName;
  signInError.value = "";
  try {
    await finish(await session.selectWorkspace(companyName));
  } catch (error) {
    signInError.value = getErrorMessage(error, "Couldn't open that workspace.");
    // The selection token expired: start again from the password.
    if (error instanceof ApiError && error.status === 401) {
      resetForm({ values: { email: email.value ?? "", password: "" } });
      step.value = "credentials";
    }
  } finally {
    selecting.value = null;
  }
}

function useAnotherAccount(): void {
  session.cancelWorkspaceSelection();
  chooseWorkspace(null);
}

// Back from set-password with a pending choice, a shared sign-in link (?company=Acme),
// or a returning user: go straight to the workspace they used last.
onMounted(() => {
  if (session.isSelectionPending()) {
    resetForm({ values: { email: session.pendingSelection?.email ?? "", password: "" } });
    branding.clear();
    step.value = "select";
    return;
  }
  const linked = typeof route.query.company === "string" ? route.query.company.trim() : "";
  if (linked) {
    chooseWorkspace(workspaces.findByName(linked) ?? { companyName: linked });
    return;
  }
  chooseWorkspace(workspaces.recent[0] ?? null);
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
      <!-- Recent workspaces on this device -->
      <section v-if="step === 'recent'" key="recent" class="grid gap-7">
        <div class="grid gap-2">
          <h1 class="text-2xl font-semibold tracking-tight">Choose a workspace</h1>
          <p class="text-sm text-muted-foreground">
            Pick a workspace you've used on this device, or sign in and choose from all of yours.
          </p>
        </div>

        <div class="grid gap-2.5">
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
        </div>

        <Button variant="outline" size="lg" class="w-full" @click="chooseWorkspace(null)">
          Sign in to another workspace
        </Button>
      </section>

      <!-- Several workspaces: pick one -->
      <section v-else-if="step === 'select'" key="select" class="grid gap-7">
        <div class="grid gap-2">
          <h1 class="text-2xl font-semibold tracking-tight">Choose a workspace</h1>
          <p class="text-sm text-muted-foreground">
            <span class="font-medium text-foreground">{{ session.pendingSelection?.email }}</span>
            belongs to several workspaces. Pick one to continue; you can switch at any time.
          </p>
        </div>

        <Alert v-if="signInError" variant="destructive">{{ signInError }}</Alert>

        <ul class="grid gap-2" :aria-busy="!!selecting">
          <li v-for="ws in choices" :key="ws.companyName">
            <button
              type="button"
              class="flex w-full cursor-pointer items-center gap-3 rounded-xl border bg-card p-3 text-left shadow-xs transition-[border-color,box-shadow,opacity] outline-none hover:border-ring/50 hover:shadow-sm focus-visible:ring-[3px] focus-visible:ring-ring/30 disabled:cursor-not-allowed disabled:opacity-60"
              :disabled="!!selecting"
              @click="pick(ws.companyName)"
            >
              <CompanyMark
                :name="ws.companyName"
                :logo-url="cachedLogo(ws.companyName)"
                size="lg"
              />
              <span class="grid min-w-0 flex-1">
                <span class="truncate text-sm font-medium">{{ ws.companyName }}</span>
                <span v-if="ws.lastUsedAt" class="truncate text-xs text-muted-foreground">
                  Used {{ fromNow(new Date(ws.lastUsedAt).toISOString()) }}
                </span>
              </span>
              <LoaderCircle
                v-if="selecting === ws.companyName"
                class="size-4 animate-spin text-muted-foreground"
              />
              <ArrowRight v-else class="size-4 text-muted-foreground" />
            </button>
          </li>
        </ul>

        <Button variant="ghost" class="justify-self-center" @click="useAnotherAccount">
          <ArrowLeft /> Use a different account
        </Button>
      </section>

      <!-- Credentials -->
      <section v-else key="credentials" class="grid gap-7">
        <div v-if="target" class="flex items-center gap-3 rounded-xl border bg-muted/40 p-2.5 pr-3">
          <CompanyMark
            :name="branding.brandName ?? target.companyName"
            :logo-url="cachedLogo(target.companyName)"
            size="lg"
          />
          <div class="grid min-w-0 flex-1 leading-tight">
            <span class="text-xs text-muted-foreground">Signing in to</span>
            <span class="truncate text-sm font-semibold">
              {{ branding.brandName ?? target.companyName }}
            </span>
          </div>
          <Button variant="ghost" size="sm" @click="changeWorkspace">Switch</Button>
        </div>

        <div class="grid gap-2">
          <h1 class="text-2xl font-semibold tracking-tight">
            {{ target ? "Welcome back" : "Sign in" }}
          </h1>
          <p class="text-sm text-muted-foreground">
            {{
              target
                ? "Sign in with your work email and password."
                : "Use your work email and password. If you belong to several workspaces, you'll choose one next."
            }}
          </p>
        </div>

        <Alert v-if="sessionEnded && !signInError" variant="warning">
          Your session expired. Please sign in again.
        </Alert>
        <Alert v-if="signInError" variant="destructive">
          {{ signInError }}
          <template v-if="target">
            <br />
            <button
              type="button"
              class="cursor-pointer font-medium text-foreground underline-offset-4 hover:underline"
              @click="chooseWorkspace(null)"
            >
              Not in {{ target.companyName }} any more? Sign in without choosing a workspace.
            </button>
          </template>
        </Alert>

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

        <button
          v-if="!target && workspaces.recent.length"
          type="button"
          class="-mt-3 cursor-pointer justify-self-center text-sm font-medium text-primary hover:underline"
          @click="step = 'recent'"
        >
          Choose a recent workspace
        </button>

        <p class="text-center text-xs leading-relaxed text-muted-foreground">
          Invited by your admin? Sign in with the one-time password from your email. We'll ask you
          to choose your own password next.
        </p>
      </section>
    </Transition>
  </AuthLayout>
</template>
