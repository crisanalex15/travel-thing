export const RETURN_PARAM = 'inapoi'

/**
 * Pagina la care se întoarce persoana după autentificare. Doar căi interne („/…”, dar nu „//…” sau „/\…”),
 * ca linkul de autentificare să nu poată fi folosit ca redirect deschis spre alt site.
 */
export function safeReturnPath(value: string | null | undefined): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) {
    return '/'
  }
  return value
}

/** `/autentificare`, cu `inapoi` doar când pagina cerută nu e cea de start. */
export function loginPath(returnTo: string): string {
  const target = safeReturnPath(returnTo)
  return target === '/' ? '/autentificare' : `/autentificare?${RETURN_PARAM}=${encodeURIComponent(target)}`
}
