import "@fontsource-variable/inter";
import "vue-sonner/style.css";
import "./assets/main.css";

import { VueQueryPlugin } from "@tanstack/vue-query";
import { createPinia } from "pinia";
import { createApp } from "vue";

import { configureHttp } from "@/lib/api/http";
import { queryClient } from "@/lib/query";
import { useSessionStore } from "@/stores/session";

import App from "./App.vue";
import router from "./router";

// Keys written by the previous (Vuetify) version of the app.
for (const key of ["token", "profile", "lastTenantId"]) {
  try {
    localStorage.removeItem(key);
  } catch {
    // Storage can be unavailable (private mode); nothing to clean up then.
  }
}

const app = createApp(App);
const pinia = createPinia();
app.use(pinia);

const session = useSessionStore(pinia);
configureHttp({
  getToken: () => session.token,
  onUnauthorized: () => {
    if (session.isAuthenticated) session.end("unauthorized");
  },
});

app.use(VueQueryPlugin, { queryClient });
app.use(router);

app.config.errorHandler = (error, _instance, info) => {
  console.error(`[app] ${info}`, error);
};

app.mount("#app");
