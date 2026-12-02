<script setup lang="ts">
import { Lock, RefreshCw, ShieldCheck, ShieldPlus } from "@lucide/vue";
import { toTypedSchema } from "@vee-validate/zod";
import { useForm } from "vee-validate";
import { computed, ref, watch } from "vue";
import { toast } from "vue-sonner";
import { z } from "zod";

import {
  Alert,
  Badge,
  Button,
  Checkbox,
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  FormField,
  Input,
  Skeleton,
} from "@/components/ui";
import { usePermissionCatalogQuery } from "@/composables/useAccess";
import { useCreateRole, useUpdateRole } from "@/composables/useRoles";
import { ApiError, getErrorMessage } from "@/lib/api/errors";
import { applyServerErrors, lazyValidation } from "@/lib/forms";
import { PERMISSIONS, productIcon } from "@/lib/permissions";
import { cn, pluralize } from "@/lib/utils";
import { useSessionStore } from "@/stores/session";
import type { PermissionGroupDto, RoleDto } from "@/types/api";

/** Creates a role (role = null), edits a custom role, or shows a role read-only. */
const props = defineProps<{ role: RoleDto | null }>();
const open = defineModel<boolean>("open", { default: false });

const session = useSessionStore();
const createRole = useCreateRole();
const updateRole = useUpdateRole();
const catalog = usePermissionCatalogQuery(open);

const isEdit = computed(() => !!props.role);
/** System roles can't be changed; nor can anything without permission to manage roles. */
const readOnly = computed(() => !!props.role?.isSystem || !session.can(PERMISSIONS.rolesManage));
const grantsAll = computed(() => !!props.role?.grantsAllPermissions);
const formError = ref("");

const { defineField, handleSubmit, errors, resetForm, setFieldError, isSubmitting } = useForm({
  validationSchema: toTypedSchema(
    z.object({
      name: z
        .string({ required_error: "Name is required." })
        .trim()
        .min(1, "Name is required.")
        .max(100, "Name cannot exceed 100 characters."),
      description: z.string().trim().max(500, "Description cannot exceed 500 characters."),
      permissions: z.array(z.string()),
    }),
  ),
  initialValues: { name: "", description: "", permissions: [] },
});

const [name, nameAttrs] = defineField("name", lazyValidation);
const [description, descriptionAttrs] = defineField("description", lazyValidation);
const [permissions] = defineField("permissions");

watch(open, (value) => {
  if (!value) return;
  formError.value = "";
  resetForm({
    values: {
      name: props.role?.name ?? "",
      description: props.role?.description ?? "",
      permissions: [...(props.role?.permissions ?? [])],
    },
  });
});

const selected = computed(() => new Set(permissions.value ?? []));

/** Only permissions of products the company subscribes to can be saved. */
const grantable = computed(
  () =>
    new Set(
      (catalog.data.value ?? [])
        .filter((group) => group.subscribed)
        .flatMap((group) => group.permissions.map((p) => p.code)),
    ),
);
/** Kept on the role after a subscription ended; the server rejects them on save. */
const stale = computed(() =>
  catalog.data.value ? [...selected.value].filter((code) => !grantable.value.has(code)) : [],
);

function isChecked(group: PermissionGroupDto, code: string): boolean {
  return grantsAll.value ? group.subscribed : selected.value.has(code);
}

const groups = computed(() =>
  (catalog.data.value ?? []).map((group) => {
    const checked = group.permissions.filter((p) => isChecked(group, p.code)).length;
    const state: boolean | "indeterminate" =
      checked === 0 ? false : checked === group.permissions.length ? true : "indeterminate";
    return { group, checked, state, editable: !readOnly.value && group.subscribed };
  }),
);

function toggle(code: string, checked: boolean): void {
  const rest = (permissions.value ?? []).filter((value) => value !== code);
  permissions.value = checked ? [...rest, code] : rest;
}

function toggleGroup(group: PermissionGroupDto, checked: boolean): void {
  const codes = group.permissions.map((p) => p.code);
  const rest = (permissions.value ?? []).filter((value) => !codes.includes(value));
  permissions.value = checked ? [...rest, ...codes] : rest;
}

const title = computed(() => {
  if (!props.role) return "New role";
  return readOnly.value ? props.role.name : `Edit ${props.role.name}`;
});

const subtitle = computed(() => {
  if (!props.role) {
    return "Choose what people with this role can see and do. Only products your company subscribes to can be granted.";
  }
  if (props.role.isSystem) return "A built-in role. It can't be changed or deleted.";
  if (readOnly.value) return "You can view this role, but not change it.";
  return "Changes apply right away to everyone with this role.";
});

const onSubmit = handleSubmit(async (values) => {
  if (readOnly.value) return;
  formError.value = "";
  const body = {
    name: values.name,
    description: values.description || null,
    permissions: values.permissions.filter((code) => grantable.value.has(code)),
  };
  try {
    if (props.role) {
      const saved = await updateRole.mutateAsync({ id: props.role.id, body });
      toast.success("Role saved", { description: `${saved.name} was updated.` });
    } else {
      const created = await createRole.mutateAsync(body);
      toast.success("Role created", {
        description: `You can now give ${created.name} to people on the Users page.`,
      });
    }
    open.value = false;
  } catch (error) {
    if (applyServerErrors(error, setFieldError, ["name", "description", "permissions"])) return;
    if (error instanceof ApiError && error.status === 409) {
      setFieldError("name", error.message);
      return;
    }
    formError.value = getErrorMessage(error, "Couldn't save the role.");
  }
});
</script>

<template>
  <Dialog v-model:open="open">
    <DialogContent
      class="sm:max-w-2xl"
      @interact-outside="isSubmitting && $event.preventDefault()"
      @escape-key-down="isSubmitting && $event.preventDefault()"
    >
      <DialogHeader>
        <div
          class="mb-2 flex size-10 items-center justify-center rounded-xl bg-primary/10 text-primary"
        >
          <Lock v-if="readOnly" class="size-5" />
          <ShieldCheck v-else-if="isEdit" class="size-5" />
          <ShieldPlus v-else class="size-5" />
        </div>
        <DialogTitle>{{ title }}</DialogTitle>
        <DialogDescription>{{ subtitle }}</DialogDescription>
      </DialogHeader>

      <form id="role-form" class="grid gap-5" novalidate @submit="onSubmit">
        <Alert v-if="formError" variant="destructive">{{ formError }}</Alert>

        <div class="grid gap-4 sm:grid-cols-[minmax(0,1fr)_minmax(0,1.4fr)]">
          <FormField v-slot="{ id, invalid, describedBy }" label="Name" :error="errors.name">
            <Input
              :id="id"
              v-model="name"
              v-bind="nameAttrs"
              :invalid="invalid"
              :aria-describedby="describedBy"
              :disabled="readOnly"
              autocomplete="off"
              placeholder="Accountant"
            />
          </FormField>
          <FormField
            v-slot="{ id, invalid, describedBy }"
            label="Description"
            optional
            :error="errors.description"
          >
            <Input
              :id="id"
              v-model="description"
              v-bind="descriptionAttrs"
              :invalid="invalid"
              :aria-describedby="describedBy"
              :disabled="readOnly"
              autocomplete="off"
              placeholder="Manages invoices and payments"
            />
          </FormField>
        </div>

        <section class="grid gap-3" aria-labelledby="role-permissions-title">
          <div class="flex items-center justify-between gap-2">
            <h3 id="role-permissions-title" class="text-sm font-medium">Permissions</h3>
            <span class="text-xs text-muted-foreground">
              {{ grantsAll ? "All permissions" : `${pluralize(selected.size, "permission")}` }}
            </span>
          </div>

          <Alert v-if="grantsAll" variant="info">
            Everyone with this role has every permission of every product your company subscribes
            to, including products added later.
          </Alert>
          <Alert v-else-if="stale.length && !readOnly" variant="warning">
            {{ pluralize(stale.length, "permission") }} on this role
            {{ stale.length === 1 ? "belongs" : "belong" }} to products your company no longer
            subscribes to. Saving removes them.
          </Alert>
          <p v-if="errors.permissions" role="alert" class="text-[13px] text-destructive">
            {{ errors.permissions }}
          </p>

          <div v-if="catalog.isPending.value" class="grid gap-3">
            <Skeleton v-for="i in 3" :key="i" class="h-28 rounded-lg" />
          </div>
          <div
            v-else-if="catalog.isError.value"
            class="flex items-center justify-between gap-3 rounded-lg border border-dashed p-4 text-sm text-muted-foreground"
          >
            {{ getErrorMessage(catalog.error.value, "Couldn't load permissions.") }}
            <Button variant="outline" size="sm" @click="catalog.refetch()">
              <RefreshCw /> Retry
            </Button>
          </div>

          <div v-else class="grid gap-3">
            <fieldset
              v-for="{ group, checked, state, editable } in groups"
              :key="group.productCode"
              :class="cn('grid gap-3 rounded-lg border p-4', !group.subscribed && 'bg-muted/40')"
            >
              <legend class="sr-only">{{ group.productName }}</legend>
              <div class="flex items-center gap-3">
                <span
                  :class="
                    cn(
                      'flex size-8 shrink-0 items-center justify-center rounded-md',
                      group.subscribed
                        ? 'bg-primary/10 text-primary'
                        : 'bg-muted text-muted-foreground',
                    )
                  "
                >
                  <component :is="productIcon(group.productCode)" class="size-4" />
                </span>
                <div class="grid min-w-0 flex-1 gap-0.5 leading-tight">
                  <span class="flex items-center gap-2 text-sm font-medium">
                    {{ group.productName }}
                    <Badge v-if="!group.subscribed" variant="outline">Not subscribed</Badge>
                  </span>
                  <span class="text-xs text-muted-foreground">
                    {{
                      group.subscribed
                        ? `${checked} of ${group.permissions.length} selected`
                        : `Your company hasn't subscribed to ${group.productName}, so these permissions can't be granted.`
                    }}
                  </span>
                </div>
                <label
                  v-if="editable"
                  class="flex cursor-pointer items-center gap-2 text-xs font-medium text-muted-foreground"
                >
                  <Checkbox
                    :model-value="state"
                    :aria-label="`All ${group.productName} permissions`"
                    @update:model-value="(value) => toggleGroup(group, value === true)"
                  />
                  All
                </label>
              </div>

              <div class="grid gap-1 sm:grid-cols-2">
                <label
                  v-for="permission in group.permissions"
                  :key="permission.code"
                  :class="
                    cn(
                      'flex gap-3 rounded-md p-2',
                      editable ? 'cursor-pointer hover:bg-muted/60' : 'cursor-not-allowed',
                    )
                  "
                  :title="permission.code"
                >
                  <Checkbox
                    class="mt-0.5"
                    :model-value="isChecked(group, permission.code)"
                    :disabled="!editable"
                    @update:model-value="(value) => toggle(permission.code, value === true)"
                  />
                  <span
                    :class="
                      cn('grid min-w-0 gap-0.5', !group.subscribed && 'text-muted-foreground')
                    "
                  >
                    <span class="text-sm font-medium">{{ permission.name }}</span>
                    <span class="text-xs leading-snug text-muted-foreground">{{
                      permission.description
                    }}</span>
                  </span>
                </label>
              </div>
            </fieldset>
          </div>
        </section>
      </form>

      <DialogFooter>
        <Button v-if="readOnly" variant="outline" @click="open = false">Close</Button>
        <template v-else>
          <Button variant="outline" :disabled="isSubmitting" @click="open = false">Cancel</Button>
          <Button
            type="submit"
            form="role-form"
            :loading="isSubmitting"
            :disabled="!catalog.data.value"
          >
            {{ isEdit ? "Save changes" : "Create role" }}
          </Button>
        </template>
      </DialogFooter>
    </DialogContent>
  </Dialog>
</template>
