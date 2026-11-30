/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Absolute backend URL for production builds served from another origin. */
  readonly VITE_API_BASE_URL?: string;
  /** Dev/preview only: where the Vite server proxies API calls. */
  readonly VITE_API_PROXY_TARGET?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
