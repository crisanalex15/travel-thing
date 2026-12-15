/** Client ID-ul web din `VITE_GOOGLE_CLIENT_ID`; null dacă lipsește. */
export function googleClientId(): string | null {
  const value = import.meta.env.VITE_GOOGLE_CLIENT_ID?.trim()
  return value ? value : null
}
