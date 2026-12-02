// Permission codes and system roles this app relies on (see the code catalog in
// Backend/docs/multi-tenant-access.md). Codes are `<product>.<area>.<action>`.

import { Factory, GraduationCap, Package, ShieldCheck, Stethoscope } from "@lucide/vue";
import type { Component } from "vue";

export const PERMISSIONS = {
  usersRead: "platform.users.read",
  usersManage: "platform.users.manage",
  rolesRead: "platform.roles.read",
  rolesManage: "platform.roles.manage",
  brandingManage: "platform.branding.manage",
} as const;

export type PlatformPermission = (typeof PERMISSIONS)[keyof typeof PERMISSIONS];

/** Seeded into every company database with fixed ids; read-only. */
export const SYSTEM_ROLES = {
  administrator: "0192f5d0-0000-7000-8000-000000000001",
  member: "0192f5d0-0000-7000-8000-000000000002",
} as const;

/** The core product of this service; always included, never subscribed to. */
export const PLATFORM_PRODUCT = "platform";

const productIcons: Record<string, Component> = {
  platform: ShieldCheck,
  erp: Factory,
  lms: GraduationCap,
  emr: Stethoscope,
};

export function productIcon(code: string): Component {
  return productIcons[code.toLowerCase()] ?? Package;
}
