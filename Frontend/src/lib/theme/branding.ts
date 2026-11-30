// Turns a company's branding settings into CSS custom properties. The same function
// drives the whole app (a <style> tag), the live preview (inline style) and the
// pre-paint cache in index.html, so all three always agree.

import type {
  BrandFontFamily,
  CompanyBrandingSettings,
  CornerRadius,
  SidebarStyle,
} from "@/types/api";

import {
  contrastRatio,
  css,
  ensureContrast,
  hexToOklch,
  isHexColor,
  WHITE,
  type Oklch,
} from "./color";

export type Mode = "light" | "dark";

export const DEFAULT_BRANDING: CompanyBrandingSettings = {
  displayName: null,
  tagline: null,
  welcomeMessage: null,
  primaryColor: "#4f46e5",
  sidebarStyle: "Default",
  cornerRadius: "Medium",
  fontFamily: "Inter",
  density: "Comfortable",
  defaultThemeMode: "System",
  supportEmail: null,
  supportUrl: null,
};

export const COLOR_PRESETS = [
  { name: "Indigo", value: "#4f46e5" },
  { name: "Blue", value: "#2563eb" },
  { name: "Sky", value: "#0284c7" },
  { name: "Teal", value: "#0d9488" },
  { name: "Emerald", value: "#059669" },
  { name: "Lime", value: "#65a30d" },
  { name: "Amber", value: "#d97706" },
  { name: "Orange", value: "#ea580c" },
  { name: "Rose", value: "#e11d48" },
  { name: "Pink", value: "#db2777" },
  { name: "Violet", value: "#7c3aed" },
  { name: "Slate", value: "#475569" },
] as const;

export const RADIUS: Record<CornerRadius, string> = {
  Sharp: "0.125rem",
  Small: "0.375rem",
  Medium: "0.625rem",
  Large: "0.875rem",
};

export const FONT_STACKS: Record<BrandFontFamily, string> = {
  Inter: `"Inter Variable", ui-sans-serif, system-ui, -apple-system, "Segoe UI", sans-serif`,
  System: `system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif`,
  Serif: `"Iowan Old Style", "Palatino Linotype", Palatino, Georgia, ui-serif, serif`,
  Rounded: `ui-rounded, "SF Pro Rounded", "Nunito", "Varela Round", "Segoe UI", system-ui, sans-serif`,
};

// App backgrounds from main.css, used for contrast checks.
const LIGHT_BG: Oklch = { l: 0.985, c: 0.002, h: 264 };
const DARK_BG: Oklch = { l: 0.16, c: 0.008, h: 270 };

export interface BrandPalette {
  /** Brand colour as the admin picked it. */
  source: Oklch;
  light: Oklch;
  dark: Oklch;
  /** True when the colour had to be nudged to stay readable. */
  adjusted: { light: boolean; dark: boolean };
}

export function brandPalette(hex: string): BrandPalette {
  const source = hexToOklch(isHexColor(hex) ? hex : DEFAULT_BRANDING.primaryColor);
  // Primary is used for text and icons too, so it needs 3:1 against the page.
  const light = ensureContrast(source, LIGHT_BG, 3.2, -1);
  const dark = ensureContrast(source, DARK_BG, 4, 1);
  const moved = (a: Oklch, b: Oklch) => Math.abs(a.l - b.l) > 0.015;
  return {
    source,
    light,
    dark,
    adjusted: { light: moved(source, light), dark: moved(source, dark) },
  };
}

/** Readable text colour on top of `bg`: white, or a deep shade of the same hue. */
function onColor(bg: Oklch): Oklch {
  const deep: Oklch = { l: 0.2, c: Math.min(bg.c, 0.05), h: bg.h };
  return contrastRatio(WHITE, bg) >= 4.5 || contrastRatio(WHITE, bg) >= contrastRatio(deep, bg)
    ? WHITE
    : deep;
}

const tint = (p: Oklch, l: number, maxC: number, factor = 0.3): Oklch => ({
  l,
  c: Math.min(p.c * factor, maxC),
  h: p.h,
});

function sidebarVars(style: SidebarStyle, p: Oklch, mode: Mode): Record<string, string> {
  if (style === "Tinted") {
    return mode === "light"
      ? {
          "--sidebar": css(tint(p, 0.968, 0.025, 0.2)),
          "--sidebar-accent": css(tint(p, 0.925, 0.045, 0.35)),
          "--sidebar-accent-foreground": css(tint(p, 0.25, 0.08, 0.6)),
          "--sidebar-border": css(tint(p, 0.9, 0.03, 0.2)),
        }
      : {
          "--sidebar": css(tint(p, 0.19, 0.03, 0.25)),
          "--sidebar-accent": css(tint(p, 0.27, 0.05, 0.35)),
          "--sidebar-accent-foreground": css(tint(p, 0.97, 0.02, 0.2)),
          "--sidebar-border": css(tint(p, 0.26, 0.03, 0.2)),
        };
  }
  if (style === "Brand") {
    // A deep, saturated brand panel with light text, in both modes.
    const panel: Oklch = {
      l: Math.min(p.l, mode === "light" ? 0.42 : 0.3),
      c: Math.min(p.c, 0.17),
      h: p.h,
    };
    return {
      "--sidebar": css(panel),
      "--sidebar-foreground": css({ l: 0.93, c: 0.02, h: p.h }),
      "--sidebar-accent": "oklch(1 0 0 / 0.14)",
      "--sidebar-accent-foreground": "oklch(1 0 0)",
      "--sidebar-border": "oklch(1 0 0 / 0.12)",
    };
  }
  return {};
}

/** CSS custom properties for one mode. */
export function brandVars(settings: CompanyBrandingSettings, mode: Mode): Record<string, string> {
  const palette = brandPalette(settings.primaryColor);
  const p = mode === "light" ? palette.light : palette.dark;

  const vars: Record<string, string> = {
    "--primary": css(p),
    "--primary-foreground": css(onColor(p)),
    "--ring": css({ ...p, l: mode === "light" ? Math.min(p.l + 0.07, 0.75) : p.l }),
    "--accent": css(mode === "light" ? tint(p, 0.953, 0.035) : tint(p, 0.27, 0.045)),
    "--accent-foreground": css(
      mode === "light" ? tint(p, 0.32, 0.12, 0.7) : tint(p, 0.94, 0.03, 0.25),
    ),
    "--radius": RADIUS[settings.cornerRadius] ?? RADIUS.Medium,
    "--font-sans": FONT_STACKS[settings.fontFamily] ?? FONT_STACKS.Inter,
    ...sidebarVars(settings.sidebarStyle, palette.source, mode),
  };
  return vars;
}

/** Overrides applied inside the sidebar when it is painted in the brand colour. */
function brandSidebarScope(settings: CompanyBrandingSettings): string {
  if (settings.sidebarStyle !== "Brand") return "";
  const h = brandPalette(settings.primaryColor).source.h.toFixed(1);
  return (
    `[data-app-sidebar]{--primary:oklch(0.99 0 0);--foreground:oklch(0.98 0.01 ${h});` +
    `--muted-foreground:oklch(0.86 0.03 ${h} / 0.78);--ring:oklch(1 0 0 / 0.6);` +
    `--background:oklch(1 0 0 / 0.1);}`
  );
}

const block = (selector: string, vars: Record<string, string>) =>
  `${selector}{${Object.entries(vars)
    .map(([k, v]) => `${k}:${v}`)
    .join(";")}}`;

/** Full stylesheet for the document: light on :root, dark on .dark. */
export function brandStylesheet(settings: CompanyBrandingSettings): string {
  const compact = settings.density === "Compact" ? ":root:root{font-size:15px}" : "";
  return [
    // Doubled specificity so these win over main.css no matter which stylesheet
    // loads first (the pre-paint script injects this before the app CSS).
    block(":root:root", brandVars(settings, "light")),
    block(":root.dark", brandVars(settings, "dark")),
    brandSidebarScope(settings),
    compact,
  ].join("\n");
}

/** Stylesheet for the live preview container (scoped, no global side effects). */
export function previewStylesheet(settings: CompanyBrandingSettings, selector: string): string {
  return [
    block(`${selector}.light`, brandVars(settings, "light")),
    block(`${selector}.dark`, brandVars(settings, "dark")),
    brandSidebarScope(settings).replace("[data-app-sidebar]", `${selector} [data-app-sidebar]`),
  ].join("\n");
}

export function settingsOf(source: CompanyBrandingSettings): CompanyBrandingSettings {
  return {
    displayName: source.displayName ?? null,
    tagline: source.tagline ?? null,
    welcomeMessage: source.welcomeMessage ?? null,
    primaryColor: (source.primaryColor ?? DEFAULT_BRANDING.primaryColor).toLowerCase(),
    sidebarStyle: source.sidebarStyle ?? DEFAULT_BRANDING.sidebarStyle,
    cornerRadius: source.cornerRadius ?? DEFAULT_BRANDING.cornerRadius,
    fontFamily: source.fontFamily ?? DEFAULT_BRANDING.fontFamily,
    density: source.density ?? DEFAULT_BRANDING.density,
    defaultThemeMode: source.defaultThemeMode ?? DEFAULT_BRANDING.defaultThemeMode,
    supportEmail: source.supportEmail ?? null,
    supportUrl: source.supportUrl ?? null,
  };
}
