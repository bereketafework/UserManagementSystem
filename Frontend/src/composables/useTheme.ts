import { useLocalStorage, usePreferredDark } from "@vueuse/core";
import { computed, ref, watchEffect } from "vue";

import type { CompanyThemeMode } from "@/types/api";

/**
 * "company" follows the default the company admin picked (System / Light / Dark);
 * the others are the user's own choice and always win.
 */
export type ThemePreference = "company" | "light" | "dark" | "auto";

// Same keys as the pre-paint script in index.html.
const preference = useLocalStorage<ThemePreference>("um.theme", "company");
const companyMode = ref<CompanyThemeMode>(readCachedCompanyMode());
const systemDark = usePreferredDark();

function readCachedCompanyMode(): CompanyThemeMode {
  try {
    const cached = JSON.parse(localStorage.getItem("um.brand.active") ?? "null") as {
      mode?: CompanyThemeMode;
    } | null;
    return cached?.mode ?? "System";
  } catch {
    return "System";
  }
}

const effective = computed<"light" | "dark" | "auto">(() => {
  if (preference.value !== "company") return preference.value;
  return companyMode.value === "Light" ? "light" : companyMode.value === "Dark" ? "dark" : "auto";
});

const resolved = computed<"light" | "dark">(() =>
  effective.value === "auto" ? (systemDark.value ? "dark" : "light") : effective.value,
);

watchEffect(() => {
  if (typeof document !== "undefined") {
    document.documentElement.classList.toggle("dark", resolved.value === "dark");
  }
});

/** Called by the branding store whenever the company's default changes. */
export function setCompanyThemeMode(mode: CompanyThemeMode): void {
  companyMode.value = mode;
}

export function useTheme() {
  function toggle(): void {
    preference.value = resolved.value === "dark" ? "light" : "dark";
  }

  return { preference, resolved, companyMode, toggle };
}
