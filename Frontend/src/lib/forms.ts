import { ApiError } from "@/lib/api/errors";

/**
 * "Reward early, punish late": validate on blur first, then live while the field is
 * invalid, so errors disappear the moment they are fixed but never nag while typing.
 * The parameter is typed structurally (not as PublicPathState<T>) so TypeScript does
 * not infer the field's value type from it and keeps the schema's own type.
 */
export const lazyValidation = (state: { errors: string[] }) => ({
  validateOnModelUpdate: state.errors.length > 0,
});

/**
 * Copies server-side validation messages onto matching form fields.
 * Returns true when at least one message was placed on a field.
 */
export function applyServerErrors<F extends string>(
  error: unknown,
  setFieldError: (field: F, message: string | undefined) => void,
  fields: readonly F[],
): boolean {
  if (!(error instanceof ApiError)) return false;
  let applied = false;
  for (const [key, message] of Object.entries(error.fieldErrors)) {
    if ((fields as readonly string[]).includes(key)) {
      setFieldError(key as F, message);
      applied = true;
    }
  }
  return applied;
}
