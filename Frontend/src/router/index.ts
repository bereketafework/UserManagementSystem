import { createRouter, createWebHistory } from "vue-router";

import { PERMISSIONS, type PlatformPermission } from "@/lib/permissions";
import { useBrandingStore } from "@/stores/branding";
import { useSessionStore } from "@/stores/session";

declare module "vue-router" {
  interface RouteMeta {
    title?: string;
    /** Reachable without signing in. */
    public?: boolean;
    /** Public pages that make no sense once signed in (login, register). */
    guestOnly?: boolean;
    /** Needs this permission in the current workspace (others go to the overview). */
    requiresPermission?: PlatformPermission;
  }
}

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  scrollBehavior: (_to, _from, saved) => saved ?? { top: 0 },
  routes: [
    // Public ------------------------------------------------------------------
    {
      path: "/login",
      name: "login",
      meta: { public: true, guestOnly: true, title: "Sign in" },
      component: () => import("@/views/auth/LoginView.vue"),
    },
    {
      path: "/set-password",
      name: "set-password",
      meta: { public: true, title: "Set your password" },
      component: () => import("@/views/auth/SetPasswordView.vue"),
    },
    {
      path: "/register",
      name: "register",
      meta: { public: true, guestOnly: true, title: "Create your workspace" },
      component: () => import("@/views/auth/RegisterView.vue"),
    },

    // Signed in (app shell) ------------------------------------------------------
    {
      path: "/",
      component: () => import("@/layouts/AppShell.vue"),
      children: [
        {
          path: "",
          name: "dashboard",
          meta: { title: "Overview" },
          component: () => import("@/views/DashboardView.vue"),
        },
        {
          path: "users",
          name: "users",
          meta: { title: "Users", requiresPermission: PERMISSIONS.usersRead },
          component: () => import("@/views/users/UsersView.vue"),
        },
        {
          path: "roles",
          name: "roles",
          meta: { title: "Roles", requiresPermission: PERMISSIONS.rolesRead },
          component: () => import("@/views/roles/RolesView.vue"),
        },
        {
          path: "company",
          name: "company",
          meta: { title: "Branding", requiresPermission: PERMISSIONS.brandingManage },
          component: () => import("@/views/company/CompanyBrandingView.vue"),
        },
        {
          path: "settings/:tab(profile|security|appearance)?",
          name: "settings",
          meta: { title: "Settings" },
          component: () => import("@/views/settings/SettingsView.vue"),
        },
      ],
    },

    // Old URLs from the previous UI (the GUID-based details page is now a sheet).
    { path: "/profile", redirect: { name: "settings", params: { tab: "profile" } } },
    { path: "/change-password", redirect: { name: "set-password" } },
    { path: "/users/:id", redirect: { name: "users" } },

    {
      path: "/:pathMatch(.*)*",
      name: "not-found",
      meta: { public: true, title: "Page not found" },
      component: () => import("@/views/NotFoundView.vue"),
    },
  ],
});

router.beforeEach((to) => {
  const session = useSessionStore();
  const signedIn = session.isSessionValid();

  if (to.meta.public) {
    return signedIn && to.meta.guestOnly ? { name: "dashboard" } : true;
  }

  if (!signedIn) {
    return { name: "login", query: to.fullPath === "/" ? undefined : { redirect: to.fullPath } };
  }

  if (to.meta.requiresPermission && !session.can(to.meta.requiresPermission)) {
    return { name: "dashboard" };
  }

  return true;
});

router.afterEach((to) => {
  // The branding store appends the company (or product) name to the tab title.
  useBrandingStore().setPageTitle(to.meta.title ?? "");
});

export default router;
