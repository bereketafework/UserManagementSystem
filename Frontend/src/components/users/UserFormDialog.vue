<script setup lang="ts">
import { Lock, Mail, RefreshCw, UserPlus } from "@lucide/vue";
import { toTypedSchema } from "@vee-validate/zod";
import { useForm } from "vee-validate";
import { computed, watch } from "vue";
import { toast } from "vue-sonner";
import { z } from "zod";

import {
  Alert,
  Button,
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  FormField,
  Input,
  Skeleton,
  Switch,
} from "@/components/ui";
import { useRolesQuery } from "@/composables/useRoles";
import { useCreateUser, useUpdateUser } from "@/composables/useUsers";
import { ApiError, getErrorMessage } from "@/lib/api/errors";
import { applyServerErrors, lazyValidation } from "@/lib/forms";
import { PERMISSIONS, SYSTEM_ROLES } from "@/lib/permissions";
import { emailField, fullNameField } from "@/lib/validation";
import { useSessionStore } from "@/stores/session";
import { useUiStore } from "@/stores/ui";
import type { UserDto } from "@/types/api";

import RoleSelector from "./RoleSelector.vue";

const props = defineProps<{ user: UserDto | null }>();
const open = defineModel<boolean>("open", { default: false });

const session = useSessionStore();
const ui = useUiStore();
const createUser = useCreateUser();
const updateUser = useUpdateUser();

const isEdit = computed(() => !!props.user);
const isSelf = computed(() => !!props.user && props.user.id === session.userId);

// Roles can only be listed (and so picked) with permission to read roles. Without it,
// new people get the Member role and existing roles are left unchanged.
const canPickRoles = computed(() => session.can(PERMISSIONS.rolesRead));
const rolesQuery = useRolesQuery(() => open.value && canPickRoles.value);
const roles = computed(() => rolesQuery.data.value ?? []);

const schema = computed(() => {
  // Your own roles are locked, so you never lock yourself out.
  const requireRole = canPickRoles.value && !isSelf.value;
  return toTypedSchema(
    z.object({
      email: isEdit.value ? z.string() : emailField(),
      fullName: fullNameField,
      roleIds: z
        .array(z.string())
        .refine((ids) => !requireRole || ids.length > 0, "Choose at least one role."),
      isActive: z.boolean(),
    }),
  );
});

const { defineField, handleSubmit, errors, resetForm, setFieldError, isSubmitting } = useForm({
  validationSchema: schema,
});

const [email, emailAttrs] = defineField("email", lazyValidation);
const [fullName, fullNameAttrs] = defineField("fullName", lazyValidation);
const [roleIds] = defineField("roleIds");
const [isActive] = defineField("isActive");

watch(open, (value) => {
  if (!value) return;
  resetForm({
    values: {
      email: props.user?.email ?? "",
      fullName: props.user?.fullName ?? "",
      roleIds: props.user ? props.user.roles.map((r) => r.id) : [SYSTEM_ROLES.member],
      isActive: props.user?.isActive ?? true,
    },
  });
});

const onSubmit = handleSubmit(async (values) => {
  try {
    if (props.user) {
      const updated = await updateUser.mutateAsync({
        id: props.user.id,
        body: {
          fullName: values.fullName,
          // Your own roles and status are locked so you cannot lock yourself out.
          roleIds: isSelf.value || !canPickRoles.value ? undefined : values.roleIds,
          isActive: isSelf.value ? undefined : values.isActive,
        },
      });
      toast.success("Changes saved", {
        description: `${updated.fullName}'s details were updated.`,
      });
    } else {
      const created = await createUser.mutateAsync({
        email: values.email,
        fullName: values.fullName,
        roleIds: canPickRoles.value ? values.roleIds : undefined,
      });
      toast.success("Invitation sent", {
        description: `We emailed ${created.email} with instructions to sign in.`,
        action: { label: "View", onClick: () => ui.openUser(created.id) },
      });
    }
    open.value = false;
  } catch (error) {
    if (applyServerErrors(error, setFieldError, ["email", "fullName", "roleIds"])) return;
    if (!isEdit.value && error instanceof ApiError && error.status === 409) {
      setFieldError("email", error.message);
      return;
    }
    toast.error(isEdit.value ? "Couldn't save changes" : "Couldn't send the invitation", {
      description: getErrorMessage(error),
    });
  }
});
</script>

<template>
  <Dialog v-model:open="open">
    <DialogContent
      class="sm:max-w-xl"
      @interact-outside="isSubmitting && $event.preventDefault()"
      @escape-key-down="isSubmitting && $event.preventDefault()"
    >
      <DialogHeader>
        <div
          class="mb-2 flex size-10 items-center justify-center rounded-xl bg-primary/10 text-primary"
        >
          <UserPlus v-if="!isEdit" class="size-5" />
          <Lock v-else-if="isSelf" class="size-5" />
          <Mail v-else class="size-5" />
        </div>
        <DialogTitle>{{ isEdit ? `Edit ${user?.fullName}` : "Invite a teammate" }}</DialogTitle>
        <DialogDescription>
          {{
            isEdit
              ? "Update their name, roles or access."
              : "They'll get an email with sign-in instructions: a one-time password if they're new, or a note to use their existing password."
          }}
        </DialogDescription>
      </DialogHeader>

      <form id="user-form" class="grid gap-5" novalidate @submit="onSubmit">
        <div class="grid gap-4 sm:grid-cols-2">
          <FormField
            v-slot="{ id, invalid, describedBy }"
            label="Full name"
            :error="errors.fullName"
          >
            <Input
              :id="id"
              v-model="fullName"
              v-bind="fullNameAttrs"
              :invalid="invalid"
              :aria-describedby="describedBy"
              autocomplete="off"
              placeholder="Jane Cooper"
            />
          </FormField>
          <FormField
            v-slot="{ id, invalid, describedBy }"
            label="Email"
            :error="errors.email"
            :hint="isEdit ? 'Email addresses cannot be changed.' : undefined"
          >
            <Input
              :id="id"
              v-model="email"
              v-bind="emailAttrs"
              :invalid="invalid"
              :aria-describedby="describedBy"
              :disabled="isEdit"
              type="email"
              autocomplete="off"
              placeholder="jane@company.com"
            />
          </FormField>
        </div>

        <FormField v-if="canPickRoles" label="Roles" :error="errors.roleIds">
          <div v-if="rolesQuery.isPending.value" class="grid gap-2 sm:grid-cols-2">
            <Skeleton v-for="i in 2" :key="i" class="h-[72px] rounded-lg" />
          </div>
          <div
            v-else-if="rolesQuery.isError.value"
            class="flex items-center justify-between gap-3 rounded-lg border border-dashed p-3.5 text-sm text-muted-foreground"
          >
            Couldn't load roles.
            <Button variant="outline" size="sm" @click="rolesQuery.refetch()">
              <RefreshCw /> Retry
            </Button>
          </div>
          <RoleSelector v-else v-model="roleIds" :roles="roles" :disabled="isSelf" />
        </FormField>
        <Alert v-else-if="!isEdit" variant="info">
          New people get the Member role. Someone who can manage roles can change it later.
        </Alert>

        <label
          v-if="isEdit"
          class="flex items-center justify-between gap-4 rounded-lg border p-3.5"
          :class="isSelf ? 'opacity-60' : 'cursor-pointer'"
        >
          <span class="grid gap-0.5">
            <span class="text-sm font-medium">Active</span>
            <span class="text-xs text-muted-foreground">
              Inactive users keep their account but can't sign in.
            </span>
          </span>
          <Switch v-model="isActive" :disabled="isSelf" />
        </label>

        <Alert v-if="isSelf" variant="info">
          You can't change your own roles or status, so you never lock yourself out.
        </Alert>
      </form>

      <DialogFooter>
        <Button variant="outline" :disabled="isSubmitting" @click="open = false">Cancel</Button>
        <Button type="submit" form="user-form" :loading="isSubmitting">
          {{ isEdit ? "Save changes" : "Send invitation" }}
        </Button>
      </DialogFooter>
    </DialogContent>
  </Dialog>
</template>
