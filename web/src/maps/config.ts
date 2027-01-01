/** Cheia Maps JavaScript API din `VITE_GOOGLE_MAPS_API_KEY`; null dacă lipsește (harta și căutarea nu merg). */
export function mapsApiKey(): string | null {
  const value = import.meta.env.VITE_GOOGLE_MAPS_API_KEY?.trim()
  return value ? value : null
}

/** Map ID-ul pentru markerele avansate; `DEMO_MAP_ID` e cel oferit de Google pentru dezvoltare. */
export function mapsMapId(): string {
  return import.meta.env.VITE_GOOGLE_MAPS_MAP_ID?.trim() || 'DEMO_MAP_ID'
}
