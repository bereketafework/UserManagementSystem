import axios from "axios";

import { toApiError } from "./errors";

/** Route prefixes exposed by the backend (see WebAPI/*ApiRoutes.cs). */
export const API = {
  tenantPublic: "/user-management-service/tenant/public/api/v1",
  tenantProtected: "/user-management-service/tenant/protected/api/v1",
  centralPublic: "/user-management-service/central/public/api/v1",
} as const;

interface HttpHooks {
  getToken: () => string | null;
  onUnauthorized: () => void;
}

// Wired up in main.ts so this module never imports the stores (no import cycles).
let hooks: HttpHooks = { getToken: () => null, onUnauthorized: () => {} };

export function configureHttp(next: HttpHooks): void {
  hooks = next;
}

export const http = axios.create({
  // Empty in development: calls go to the Vite server, which proxies them.
  baseURL: import.meta.env.VITE_API_BASE_URL || "",
  timeout: 30_000,
  headers: {
    "Content-Type": "application/json",
    Accept: "application/json",
  },
});

http.interceptors.request.use((config) => {
  // A call may bring its own token (workspace selection during sign-in).
  const token = hooks.getToken();
  if (token && !config.headers.has("Authorization")) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

http.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    // An expired or revoked token on a protected call ends the session.
    if (
      axios.isAxiosError(error) &&
      error.response?.status === 401 &&
      error.config?.url?.includes("/protected/")
    ) {
      hooks.onUnauthorized();
    }
    return Promise.reject(toApiError(error));
  },
);
