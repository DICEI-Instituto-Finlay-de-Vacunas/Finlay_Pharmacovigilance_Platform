/// <reference types="vite/client" />
/// <reference types="vite-plugin-pwa/client" />

interface ImportMetaEnv {
  readonly VITE_API_BASE_URL?: string;
  readonly VITE_API_TIMEOUT?: string;
  readonly VITE_FRIENDLYCAPTCHA_SITE_KEY?: string;
  /** Text shown on every page when this is a pilot. */
  readonly VITE_PILOT_NOTICE?: string;
}
