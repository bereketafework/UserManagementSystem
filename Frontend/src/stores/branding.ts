import { StorageSerializers, useLocalStorage } from "@vueuse/core";
import { defineStore } from "pinia";
import { computed, ref, watchEffect } from "vue";

import { setCompanyThemeMode } from "@/composables/useTheme";
import { brandStylesheet, settingsOf } from "@/lib/theme/branding";
import type { CompanyBranding } from "@/types/api";

const STYLE_ID = "um-brand";
const ACTIVE_KEY = "um.brand.active"; // read by the pre-paint script in index.html
const MAX_CACHED = 5;
const DEFAULT_FAVICON = "/favicon.svg";
const PRODUCT_NAME = "User Management";

const keyOf = (companyName: string) => companyName.trim().toLowerCase();

interface CachedBranding {
  branding: CompanyBranding;
  savedAt: number;
}

/**
 * The company look currently applied to the app: CSS tokens, favicon and tab title.
 * Each company's branding is cached on the device, so it is applied instantly on the
 * next visit (no flash of the default theme) and shown on the sign-in page for
 * companies this device has used before - without any public branding endpoint.
 */
export const useBrandingStore = defineStore("branding", () => {
  const active = ref<CompanyBranding | null>(null);
  const pageTitle = ref("");
  const cache = useLocalStorage<Record<string, CachedBranding>>(
    "um.brand.cache",
    {},
    {
      serializer: StorageSerializers.object,
    },
  );

  const brandName = computed(
    () => active.value?.displayName?.trim() || active.value?.companyName || null,
  );
  const logoUrl = computed(() => active.value?.logo?.dataUrl ?? null);

  function writeStyle(cssText: string | null): void {
    let el = document.getElementById(STYLE_ID) as HTMLStyleElement | null;
    if (!cssText) {
      el?.remove();
      return;
    }
    if (!el) {
      el = document.createElement("style");
      el.id = STYLE_ID;
      document.head.appendChild(el);
    }
    el.textContent = cssText;
  }

  function writeFavicon(href: string | null): void {
    const link =
      document.querySelector<HTMLLinkElement>("link[rel='icon']") ??
      Object.assign(document.createElement("link"), { rel: "icon" });
    link.href = href ?? DEFAULT_FAVICON;
    link.type = href ? (active.value?.logo?.contentType ?? "image/png") : "image/svg+xml";
    if (!link.isConnected) document.head.appendChild(link);
  }

  function apply(branding: CompanyBranding, options: { persist?: boolean } = {}): void {
    active.value = branding;
    const cssText = brandStylesheet(settingsOf(branding));
    writeStyle(cssText);
    writeFavicon(branding.logo?.dataUrl ?? null);
    setCompanyThemeMode(branding.defaultThemeMode ?? "System");

    if (options.persist !== false) {
      try {
        localStorage.setItem(
          ACTIVE_KEY,
          JSON.stringify({ css: cssText, mode: branding.defaultThemeMode }),
        );
      } catch {
        // Storage full or blocked: the theme still applies for this visit.
      }
      remember(branding);
    }
  }

  function remember(branding: CompanyBranding): void {
    // Keep only the most recent companies; skip very large logos to protect storage.
    const logoTooBig = (branding.logo?.dataUrl.length ?? 0) > 300_000;
    const entry: CachedBranding = {
      branding: logoTooBig ? { ...branding, logo: null } : branding,
      savedAt: Date.now(),
    };
    const next = { ...cache.value, [keyOf(branding.companyName)]: entry };
    const keys = Object.keys(next).sort((a, b) => next[b]!.savedAt - next[a]!.savedAt);
    cache.value = Object.fromEntries(keys.slice(0, MAX_CACHED).map((k) => [k, next[k]!]));
  }

  function cachedFor(companyName: string): CompanyBranding | null {
    return cache.value[keyOf(companyName)]?.branding ?? null;
  }

  /** Sign-in page: show a remembered company's look while the user types. */
  function previewCompany(companyName: string): void {
    const cached = cachedFor(companyName);
    if (cached) apply(cached, { persist: false });
    else clear();
  }

  function clear(): void {
    active.value = null;
    writeStyle(null);
    writeFavicon(null);
    setCompanyThemeMode("System");
    try {
      localStorage.removeItem(ACTIVE_KEY);
    } catch {
      // ignore
    }
  }

  function forget(companyName: string): void {
    const rest = { ...cache.value };
    delete rest[keyOf(companyName)];
    cache.value = rest;
  }

  function setPageTitle(title: string): void {
    pageTitle.value = title;
  }

  watchEffect(() => {
    const suffix = brandName.value ?? PRODUCT_NAME;
    document.title = pageTitle.value ? `${pageTitle.value} · ${suffix}` : suffix;
  });

  return {
    active,
    brandName,
    logoUrl,
    apply,
    cachedFor,
    previewCompany,
    clear,
    forget,
    setPageTitle,
  };
});
