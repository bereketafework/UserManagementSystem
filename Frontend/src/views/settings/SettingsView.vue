<script setup lang="ts">
import {
  Building2,
  CalendarPlus,
  Clock,
  KeyRound,
  LogIn,
  LogOut,
  Monitor,
  Moon,
  Palette,
  Pencil,
  RefreshCw,
  ShieldCheck,
  Sun,
  User,
} from "@lucide/vue";
import { toTypedSchema } from "@vee-validate/zod";
import { useForm } from "vee-validate";
import { computed } from "vue";
import { useRoute, useRouter } from "vue-router";
import { toast } from "vue-sonner";
import { z } from "zod";

import EmptyState from "@/components/shared/EmptyState.vue";
import PageHeader from "@/components/shared/PageHeader.vue";
import PasswordInput from "@/components/shared/PasswordInput.vue";
import PasswordStrength from "@/components/shared/PasswordStrength.vue";
import {
  Avatar,
  Button,
  Card,
  CardContent,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
  FormField,
  Skeleton,
  Tabs,
  TabsContent,
  TabsList,
  TabsTrigger,
} from "@/components/ui";
import RoleBadges from "@/components/users/RoleBadges.vue";
import { useSessionActions } from "@/composables/useSessionActions";
import { useTheme, type ThemePreference } from "@/composables/useTheme";
import { useMeQuery } from "@/composables/useUsers";
import { getErrorMessage } from "@/lib/api/errors";
import { formatDate, formatDateTime, fromNow } from "@/lib/format";
import { applyServerErrors, lazyValidation } from "@/lib/forms";
import { PERMISSIONS } from "@/lib/permissions";
import { cn } from "@/lib/utils";
import { passwordChangeShape, refinePasswordChange } from "@/lib/validation";
import { useSessionStore } from "@/stores/session";
import { useUserActionsStore } from "@/stores/userActions";

type Tab = "profile" | "security" | "appearance";

const route = useRoute();
const router = useRouter();
const session = useSessionStore();
const actions = useUserActionsStore();
const { preference, companyMode } = useTheme();

/** What each theme card previews; "Company default" shows the company setting. */
function previewOf(value: ThemePreference): "light" | "dark" | "auto" {
  if (value !== "company") return value;
  return companyMode.value === "Light" ? "light" : companyMode.value === "Dark" ? "dark" : "auto";
}
const { signOut } = useSessionActions();
const { data: me, isPending, isError, error, refetch } = useMeQuery();
const canManageUsers = computed(() => session.can(PERMISSIONS.usersManage));

const tab = computed<Tab>({
  get: () => (route.params.tab as Tab) || "profile",
  set: (value) => void router.replace({ name: "settings", params: { tab: value } }),
});

// Change password ----------------------------------------------------------------
const { defineField, handleSubmit, errors, isSubmitting, resetForm, setFieldError } = useForm({
  validationSchema: toTypedSchema(refinePasswordChange(z.object(passwordChangeShape))),
  initialValues: { currentPassword: "", newPassword: "", confirmPassword: "" },
});
const [currentPassword, currentAttrs] = defineField("currentPassword", lazyValidation);
const [newPassword, newAttrs] = defineField("newPassword", lazyValidation);
const [confirmPassword, confirmAttrs] = defineField("confirmPassword", lazyValidation);

const changePassword = handleSubmit(async (values) => {
  // One password for the account, shared by every workspace it belongs to.
  const email = me.value?.email ?? session.profile?.email;
  if (!email) return;
  try {
    await session.changePassword(email, values.currentPassword, values.newPassword);
    resetForm();
    void refetch();
    toast.success("Password updated", {
      description: "Use your new password next time you sign in.",
    });
  } catch (err) {
    if (!applyServerErrors(err, setFieldError, ["currentPassword", "newPassword"])) {
      setFieldError("currentPassword", getErrorMessage(err, "Couldn't change your password."));
    }
  }
});

const sessionExpires = computed(() =>
  session.expiresAt ? new Date(session.expiresAt).toISOString() : null,
);

const themes: { value: ThemePreference; label: string; icon: typeof Sun }[] = [
  { value: "company", label: "Company default", icon: Building2 },
  { value: "light", label: "Light", icon: Sun },
  { value: "dark", label: "Dark", icon: Moon },
  { value: "auto", label: "System", icon: Monitor },
];
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeader title="Settings" description="Manage your profile, password and preferences." />

    <Tabs v-model="tab" class="grid gap-6">
      <TabsList>
        <TabsTrigger value="profile"><User /> Profile</TabsTrigger>
        <TabsTrigger value="security"><ShieldCheck /> Security</TabsTrigger>
        <TabsTrigger value="appearance"><Palette /> Appearance</TabsTrigger>
      </TabsList>

      <!-- Profile -->
      <TabsContent value="profile" class="grid gap-6 outline-none">
        <Card v-if="isPending">
          <CardContent class="flex items-center gap-5">
            <Skeleton class="size-16 rounded-full" />
            <div class="grid flex-1 gap-2">
              <Skeleton class="h-5 w-48" />
              <Skeleton class="h-4 w-64" />
            </div>
          </CardContent>
        </Card>

        <Card v-else-if="isError || !me">
          <EmptyState
            :icon="User"
            tone="destructive"
            title="Couldn't load your profile"
            :description="getErrorMessage(error)"
          >
            <Button variant="outline" size="sm" @click="refetch()"><RefreshCw /> Try again</Button>
          </EmptyState>
        </Card>

        <template v-else>
          <Card class="overflow-hidden">
            <div
              class="h-24 bg-gradient-to-r from-primary/20 via-primary/10 to-transparent"
              aria-hidden="true"
            />
            <CardContent class="-mt-12 flex flex-col gap-5 sm:flex-row sm:items-end">
              <Avatar
                :name="me.fullName"
                :seed="me.email"
                size="xl"
                class="size-20 text-xl ring-4 ring-card"
              />
              <div class="grid min-w-0 flex-1 gap-1">
                <h2 class="truncate text-xl font-semibold tracking-tight">{{ me.fullName }}</h2>
                <p class="truncate text-sm text-muted-foreground">{{ me.email }}</p>
              </div>
              <div class="flex flex-wrap items-center gap-2">
                <RoleBadges :roles="me.roles" />
                <Button v-if="canManageUsers" variant="outline" size="sm" @click="actions.edit(me)">
                  <Pencil /> Edit name
                </Button>
              </div>
            </CardContent>
            <CardFooter v-if="!canManageUsers" class="text-xs text-muted-foreground">
              To change your name or roles, ask a workspace administrator.
            </CardFooter>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Account details</CardTitle>
              <CardDescription>Information about your account in this workspace.</CardDescription>
            </CardHeader>
            <CardContent>
              <dl class="grid gap-x-8 gap-y-5 sm:grid-cols-2">
                <div class="flex gap-3">
                  <Building2 class="mt-0.5 size-4 shrink-0 text-muted-foreground" />
                  <div class="grid gap-0.5">
                    <dt class="text-xs text-muted-foreground">Workspace</dt>
                    <dd class="text-sm font-medium">{{ session.workspace?.companyName }}</dd>
                  </div>
                </div>
                <div class="flex gap-3">
                  <CalendarPlus class="mt-0.5 size-4 shrink-0 text-muted-foreground" />
                  <div class="grid gap-0.5">
                    <dt class="text-xs text-muted-foreground">Member since</dt>
                    <dd class="text-sm font-medium">{{ formatDate(me.createdAt) }}</dd>
                  </div>
                </div>
                <div class="flex gap-3">
                  <LogIn class="mt-0.5 size-4 shrink-0 text-muted-foreground" />
                  <div class="grid gap-0.5">
                    <dt class="text-xs text-muted-foreground">Last sign-in</dt>
                    <dd class="text-sm font-medium" :title="formatDateTime(me.lastLoginAt)">
                      {{ fromNow(me.lastLoginAt) }}
                    </dd>
                  </div>
                </div>
                <div class="flex gap-3">
                  <KeyRound class="mt-0.5 size-4 shrink-0 text-muted-foreground" />
                  <div class="grid gap-0.5">
                    <dt class="text-xs text-muted-foreground">Password last changed</dt>
                    <dd class="text-sm font-medium" :title="formatDateTime(me.passwordChangedAt)">
                      {{ fromNow(me.passwordChangedAt) }}
                    </dd>
                  </div>
                </div>
              </dl>
            </CardContent>
          </Card>
        </template>
      </TabsContent>

      <!-- Security -->
      <TabsContent
        value="security"
        class="grid gap-6 outline-none lg:grid-cols-[minmax(0,1fr)_320px]"
      >
        <Card>
          <CardHeader>
            <CardTitle>Change password</CardTitle>
            <CardDescription
              >Your password is shared by every workspace you belong to. Use a strong one you don't
              use anywhere else.</CardDescription
            >
          </CardHeader>
          <form novalidate @submit="changePassword">
            <CardContent class="grid max-w-lg gap-4">
              <FormField
                v-slot="{ id, invalid, describedBy }"
                label="Current password"
                :error="errors.currentPassword"
              >
                <PasswordInput
                  :id="id"
                  v-model="currentPassword"
                  v-bind="currentAttrs"
                  :invalid="invalid"
                  :aria-describedby="describedBy"
                  autocomplete="current-password"
                />
              </FormField>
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
            </CardContent>
            <CardFooter class="justify-end">
              <Button type="submit" :loading="isSubmitting">Update password</Button>
            </CardFooter>
          </form>
        </Card>

        <Card class="h-fit">
          <CardHeader>
            <CardTitle>This session</CardTitle>
            <CardDescription>You're signed in on this browser.</CardDescription>
          </CardHeader>
          <CardContent class="grid gap-4">
            <div class="flex items-start gap-3 rounded-lg border bg-muted/40 p-3">
              <Clock class="mt-0.5 size-4 shrink-0 text-muted-foreground" />
              <div class="grid gap-0.5 text-sm">
                <span class="font-medium"
                  >Expires {{ fromNow(sessionExpires, "when you sign out") }}</span
                >
                <span class="text-xs text-muted-foreground">{{
                  formatDateTime(sessionExpires)
                }}</span>
              </div>
            </div>
            <Button variant="outline" class="w-full" @click="signOut"><LogOut /> Sign out</Button>
          </CardContent>
        </Card>
      </TabsContent>

      <!-- Appearance -->
      <TabsContent value="appearance" class="outline-none">
        <Card>
          <CardHeader>
            <CardTitle>Theme</CardTitle>
            <CardDescription>Choose how the app looks on this device.</CardDescription>
          </CardHeader>
          <CardContent>
            <div
              class="grid gap-4 sm:grid-cols-2 xl:grid-cols-4"
              role="radiogroup"
              aria-label="Theme"
            >
              <button
                v-for="option in themes"
                :key="option.value"
                type="button"
                role="radio"
                :aria-checked="preference === option.value"
                :class="
                  cn(
                    'group grid cursor-pointer gap-3 rounded-xl border p-2 text-left transition-[border-color,box-shadow] outline-none hover:border-ring/50 focus-visible:ring-[3px] focus-visible:ring-ring/30',
                    preference === option.value && 'border-primary ring-1 ring-primary',
                  )
                "
                @click="preference = option.value"
              >
                <!-- Mini preview -->
                <div
                  :class="
                    cn(
                      'grid h-28 grid-cols-[28%_1fr] overflow-hidden rounded-lg border',
                      previewOf(option.value) === 'dark' &&
                        'border-white/10 bg-[oklch(0.16_0.008_270)]',
                      previewOf(option.value) === 'light' && 'bg-[oklch(0.985_0.002_264)]',
                      previewOf(option.value) === 'auto' &&
                        'bg-gradient-to-r from-[oklch(0.985_0.002_264)] from-50% to-[oklch(0.16_0.008_270)] to-50%',
                    )
                  "
                  aria-hidden="true"
                >
                  <div
                    :class="
                      cn(
                        'grid content-start gap-1.5 border-r p-2',
                        previewOf(option.value) === 'dark'
                          ? 'border-white/10 bg-white/5'
                          : 'bg-black/[0.03]',
                      )
                    "
                  >
                    <span class="h-1.5 w-full rounded bg-primary" />
                    <span
                      :class="
                        cn(
                          'h-1.5 w-3/4 rounded',
                          previewOf(option.value) === 'dark' ? 'bg-white/20' : 'bg-black/10',
                        )
                      "
                    />
                    <span
                      :class="
                        cn(
                          'h-1.5 w-2/3 rounded',
                          previewOf(option.value) === 'dark' ? 'bg-white/20' : 'bg-black/10',
                        )
                      "
                    />
                  </div>
                  <div class="grid content-start gap-2 p-2.5">
                    <span
                      :class="
                        cn(
                          'h-2 w-1/2 rounded',
                          previewOf(option.value) === 'dark' ? 'bg-white/30' : 'bg-black/15',
                        )
                      "
                    />
                    <span
                      :class="
                        cn(
                          'h-10 rounded-md border',
                          previewOf(option.value) === 'dark'
                            ? 'border-white/10 bg-white/5'
                            : 'bg-white',
                        )
                      "
                    />
                  </div>
                </div>
                <span class="flex items-center gap-2 px-1 pb-1 text-sm font-medium">
                  <component :is="option.icon" class="size-4 text-muted-foreground" />
                  {{ option.label }}
                </span>
              </button>
            </div>
          </CardContent>
        </Card>
      </TabsContent>
    </Tabs>
  </div>
</template>
