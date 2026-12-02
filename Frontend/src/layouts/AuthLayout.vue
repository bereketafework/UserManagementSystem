<script setup lang="ts">
import { Check, KeyRound, Layers, ShieldCheck } from "@lucide/vue";

import AppLogo from "@/components/shared/AppLogo.vue";
import ThemeToggle from "@/components/layout/ThemeToggle.vue";
import { Avatar } from "@/components/ui";

const features = [
  {
    icon: Layers,
    title: "An isolated workspace per company",
    text: "Every company's data lives in its own database.",
  },
  {
    icon: ShieldCheck,
    title: "Roles and permissions",
    text: "Custom roles per company, for the products it uses.",
  },
  {
    icon: KeyRound,
    title: "Secure onboarding",
    text: "Invites use one-time passwords, then users set their own.",
  },
];

const preview = [
  { name: "Amara Okafor", role: "Administrator", tone: "bg-success" },
  { name: "Lucas Meyer", role: "Member", tone: "bg-success" },
  { name: "Hana Tadesse", role: "Member", tone: "bg-warning" },
];
</script>

<template>
  <div class="grid min-h-dvh lg:grid-cols-[minmax(0,1fr)_minmax(0,1.05fr)]">
    <!-- Form side -->
    <div class="flex min-h-dvh flex-col px-5 py-6 sm:px-10">
      <header class="flex items-center justify-between gap-4">
        <RouterLink
          to="/"
          class="rounded-md outline-none focus-visible:ring-[3px] focus-visible:ring-ring/40"
        >
          <AppLogo with-text />
        </RouterLink>
        <div class="flex items-center gap-2 text-sm">
          <slot name="header-action" />
          <ThemeToggle />
        </div>
      </header>

      <main class="flex flex-1 items-center justify-center py-10">
        <div class="w-full max-w-[400px]">
          <slot />
        </div>
      </main>

      <footer class="text-center text-xs text-muted-foreground sm:text-left">
        © {{ new Date().getFullYear() }} User Management · Multi-tenant access control
      </footer>
    </div>

    <!-- Brand side -->
    <aside
      class="relative hidden overflow-hidden bg-[oklch(0.27_0.09_277)] text-white lg:flex lg:flex-col lg:justify-between lg:p-12 xl:p-16"
      aria-hidden="true"
    >
      <div
        class="absolute -top-40 -right-32 size-[520px] rounded-full bg-[oklch(0.58_0.24_285)] opacity-50 blur-3xl"
      />
      <div
        class="absolute -bottom-48 -left-24 size-[460px] rounded-full bg-[oklch(0.55_0.2_255)] opacity-40 blur-3xl"
      />
      <div
        class="absolute inset-0 bg-grid [mask-image:radial-gradient(ellipse_at_center,black,transparent_75%)] text-white/[0.06]"
      />

      <div class="relative max-w-lg">
        <p class="text-sm font-medium text-white/70">Built for growing teams</p>
        <h2
          class="mt-3 text-4xl leading-[1.1] font-semibold tracking-tight text-balance xl:text-5xl"
        >
          Everyone on your team, in one secure place.
        </h2>
        <ul class="mt-10 grid gap-6">
          <li v-for="feature in features" :key="feature.title" class="flex gap-4">
            <span
              class="flex size-10 shrink-0 items-center justify-center rounded-xl bg-white/10 ring-1 ring-white/15 backdrop-blur"
            >
              <component :is="feature.icon" class="size-5" />
            </span>
            <span class="grid gap-0.5">
              <span class="font-medium">{{ feature.title }}</span>
              <span class="text-sm text-white/65">{{ feature.text }}</span>
            </span>
          </li>
        </ul>
      </div>

      <!-- Product preview -->
      <div
        class="relative mt-12 max-w-md rounded-2xl bg-white/[0.07] p-4 shadow-2xl ring-1 ring-white/15 backdrop-blur-md"
      >
        <div class="mb-3 flex items-center justify-between px-1">
          <span class="text-sm font-medium">Team</span>
          <span class="rounded-full bg-white/10 px-2 py-0.5 text-[11px] text-white/70"
            >3 members</span
          >
        </div>
        <ul class="grid gap-1.5">
          <li
            v-for="person in preview"
            :key="person.name"
            class="flex items-center gap-3 rounded-xl bg-white/[0.06] px-3 py-2.5"
          >
            <Avatar :name="person.name" size="sm" class="ring-white/20" />
            <span class="flex-1 text-sm">{{ person.name }}</span>
            <span class="text-xs text-white/60">{{ person.role }}</span>
            <span :class="['size-2 rounded-full', person.tone]" />
          </li>
        </ul>
        <div class="mt-3 flex items-center gap-2 px-1 text-xs text-white/60">
          <Check class="size-3.5" /> Invitation sent to hana@acme.co
        </div>
      </div>
    </aside>
  </div>
</template>
