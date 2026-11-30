import { fileURLToPath, URL } from "node:url";

import tailwindcss from "@tailwindcss/vite";
import vue from "@vitejs/plugin-vue";
import { defineConfig, loadEnv, type ProxyOptions } from "vite";

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "");

  // Every API call goes to the Vite server, which proxies it to the backend, so the
  // browser never makes a cross-origin request. The backend redirects HTTP to HTTPS,
  // so proxy straight to HTTPS (secure: false accepts the ASP.NET Core dev cert).
  const proxy: Record<string, ProxyOptions> = {
    "/user-management-service": {
      target: env.VITE_API_PROXY_TARGET || "https://localhost:9501",
      changeOrigin: true,
      secure: false,
    },
  };

  return {
    plugins: [vue(), tailwindcss()],
    resolve: {
      alias: {
        "@": fileURLToPath(new URL("./src", import.meta.url)),
      },
    },
    server: { port: 5173, proxy },
    preview: { port: 4173, proxy },
    build: {
      target: "es2022",
      rollupOptions: {
        output: {
          // Long-lived vendor chunks: app deploys don't bust the framework cache.
          manualChunks: {
            vue: ["vue", "vue-router", "pinia"],
            ui: ["reka-ui", "@vueuse/core", "vue-sonner"],
            data: ["@tanstack/vue-query", "@tanstack/vue-table", "axios"],
            forms: ["vee-validate", "@vee-validate/zod", "zod"],
          },
        },
      },
    },
  };
});
