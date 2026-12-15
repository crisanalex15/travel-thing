/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Client ID-ul OAuth web din Google Cloud (nu e secret). Fără el, butonul Google lipsește. */
  readonly VITE_GOOGLE_CLIENT_ID?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
