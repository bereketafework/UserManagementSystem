<script setup lang="ts">
import { Lock, Mail, UserPlus } from "@lucide/vue";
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
  Switch,
} from "@/components/ui";
import { useCreateUser, useUpdateUser } from "@/composables/useUsers";
import { ApiError, getErrorMessage } from "@/lib/api/errors";
import { applyServerErrors, lazyValidation } from "@/lib/forms";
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

const role = z.enum(["Admin", "Member"]);
const createSchema = toTypedSchema(
  z.object({ email: emailField(), fullName: fullNameField, role, isActive: z.boolean() }),
);
const editSchema = toTypedSchema(
  z.object({ email: z.string(), fullName: fullNameField, role, isActive: z.boolean() }),
);

const { defineField, handleSubmit, errors, resetForm, setFieldError, isSubmitting } = useForm({
  validationSchema: computed(() => (isEdit.value ? editSchema : createSchema)),
});

const [email, emailAttrs] = defineField("email", lazyValidation);
const [fullName, fullNameAttrs] = defineField("fullName", lazyValidation);
const [roleValue] = defineField("role");
const [isActive] = defineField("isActive");

watch(open, (value) => {
  if (!value) return;
  resetForm({
    values: {
      email: props.user?.email ?? "",
      fullName: props.user?.fullName ?? "",
      role: props.user?.role ?? "Member",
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
          // Your own role and status are locked so you cannot lock yourself out.
          role: isSelf.value ? undefined : values.role,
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
        role: values.role,
      });
      toast.success("Invitation sent", {
        description: `${created.email} will receive a one-time password by email.`,
        action: { label: "View", onClick: () => ui.openUser(created.id) },
      });
    }
    open.value = false;
  } catch (error) {
    if (applyServerErrors(error, setFieldError, ["email", "fullName", "role"])) return;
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
              ? "Update their name, role or access."
              : "They'll get an email with a one-time password and choose their own password on first sign-in."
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

        <FormField label="Role" :error="errors.role">
          <RoleSelector v-model="roleValue" :disabled="isSelf" />
        </FormField>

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
          You can't change your own role or status, so you never lock yourself out.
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
