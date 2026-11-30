// Zod schemas mirroring the backend FluentValidation rules, so most mistakes are
// caught before a request is sent. The server stays the source of truth.

import { z } from "zod";

export const PASSWORD_MIN = 8;
export const PASSWORD_MAX = 128;

export const emailField = (label = "Email") =>
  z
    .string({ required_error: `${label} is required.` })
    .trim()
    .min(1, `${label} is required.`)
    .max(256, `${label} cannot exceed 256 characters.`)
    .email("Enter a valid email address.");

export const companyNameField = z
  .string({ required_error: "Company name is required." })
  .trim()
  .min(1, "Company name is required.")
  .max(200, "Company name cannot exceed 200 characters.")
  .regex(/[A-Za-z0-9]/, "Company name must contain at least one letter or digit.");

export const fullNameField = z
  .string({ required_error: "Full name is required." })
  .trim()
  .min(1, "Full name is required.")
  .max(200, "Full name cannot exceed 200 characters.");

/** Same policy as AuthConstants.ValidStrongPassword in the backend. */
export const passwordRules = [
  { label: `At least ${PASSWORD_MIN} characters`, test: (v: string) => v.length >= PASSWORD_MIN },
  { label: "An uppercase letter", test: (v: string) => /[A-Z]/.test(v) },
  { label: "A lowercase letter", test: (v: string) => /[a-z]/.test(v) },
  { label: "A number", test: (v: string) => /\d/.test(v) },
  { label: "A special character", test: (v: string) => /[^A-Za-z0-9]/.test(v) },
] as const;

export const strongPasswordField = z
  .string({ required_error: "New password is required." })
  .min(1, "New password is required.")
  .max(PASSWORD_MAX, `At most ${PASSWORD_MAX} characters.`)
  .superRefine((value, ctx) => {
    const missing = passwordRules.filter((rule) => !rule.test(value));
    if (missing.length) {
      ctx.addIssue({
        code: z.ZodIssueCode.custom,
        message: `Password needs: ${missing.map((r) => r.label.toLowerCase()).join(", ")}.`,
      });
    }
  });

/** Shared by set-password (OTP) and change-password (signed in). */
export const passwordChangeShape = {
  currentPassword: z
    .string({ required_error: "This field is required." })
    .min(1, "This field is required."),
  newPassword: strongPasswordField,
  confirmPassword: z
    .string({ required_error: "Please confirm the new password." })
    .min(1, "Please confirm the new password."),
};

export function refinePasswordChange<
  T extends { currentPassword: string; newPassword: string; confirmPassword: string },
>(schema: z.ZodType<T>) {
  return schema
    .refine((v) => v.newPassword !== v.currentPassword, {
      path: ["newPassword"],
      message: "Choose a password different from the current one.",
    })
    .refine((v) => v.newPassword === v.confirmPassword, {
      path: ["confirmPassword"],
      message: "Passwords do not match.",
    });
}

export function passwordScore(value: string): number {
  if (!value) return 0;
  const passed = passwordRules.filter((rule) => rule.test(value)).length;
  const lengthBonus = value.length >= 14 ? 1 : 0;
  // 0..4 for the meter.
  return Math.min(4, Math.max(1, Math.round(((passed + lengthBonus) / 6) * 4)));
}
