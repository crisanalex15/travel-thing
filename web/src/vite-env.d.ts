/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Client ID-ul OAuth web din Google Cloud (nu e secret). Fără el, butonul Google lipsește. */
  readonly VITE_GOOGLE_CLIENT_ID?: string
  /** Cheia Maps JavaScript API (restricționată la domeniul aplicației). Fără ea, harta și căutarea lipsesc. */
  readonly VITE_GOOGLE_MAPS_API_KEY?: string
  /** Map ID-ul pentru markere; implicit `DEMO_MAP_ID`. */
  readonly VITE_GOOGLE_MAPS_MAP_ID?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
