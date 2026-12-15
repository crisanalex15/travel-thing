// Sesiunea aplicației web (design, deciziile 5 și 6).
// Token-ul de acces stă doar în memoria paginii: nu ajunge niciodată în localStorage, sessionStorage sau cookie.
// Refresh token-ul e în cookie-ul httpOnly `itinerar_rt`, pe care îl trimite browserul spre /auth.

export type SessionStatus = 'loading' | 'authenticated' | 'anonymous'

type Listener = () => void

const REFRESH_LOCK = 'itinerar-refresh'

let accessToken: string | null = null
let status: SessionStatus = 'loading'
let refreshInFlight: Promise<boolean> | null = null
const listeners = new Set<Listener>()

function notify() {
  for (const listener of listeners) {
    listener()
  }
}

export function subscribe(listener: Listener): () => void {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export function getStatus(): SessionStatus {
  return status
}

export function getAccessToken(): string | null {
  return accessToken
}

/** După login, login cu Google sau o reînnoire reușită. */
export function startSession(token: string) {
  accessToken = token
  status = 'authenticated'
  notify()
}

/** După deconectare sau o reînnoire refuzată. */
export function endSession() {
  accessToken = null
  status = 'anonymous'
  notify()
}

/**
 * Reînnoiește sesiunea din cookie. Cererile simultane din același tab așteaptă aceeași promisiune,
 * iar între tab-uri reînnoirile trec pe rând prin Web Locks: al doilea tab trimite cookie-ul deja rotit
 * de primul, deci backend-ul nu vede o refolosire a refresh token-ului.
 */
export function refreshOnce(): Promise<boolean> {
  refreshInFlight ??= withRefreshLock(refreshFromCookie).finally(() => {
    refreshInFlight = null
  })
  return refreshInFlight
}

function withRefreshLock(run: () => Promise<boolean>): Promise<boolean> {
  const locks = typeof navigator === 'undefined' ? undefined : navigator.locks
  return locks?.request ? locks.request(REFRESH_LOCK, run) : run()
}

async function refreshFromCookie(): Promise<boolean> {
  try {
    // fetch direct, nu clientul API: reînnoirea nu trece prin middleware-ul care la 401 ar cere altă reînnoire.
    const response = await fetch(new URL('/auth/refresh', location.origin), {
      method: 'POST',
      credentials: 'same-origin',
    })
    if (response.ok) {
      const body = (await response.json()) as { accessToken?: string }
      if (body.accessToken) {
        startSession(body.accessToken)
        return true
      }
    }
  } catch {
    // Server indisponibil: persoana e tratată ca neautentificată.
  }

  endSession()
  return false
}

/** Doar pentru teste: readuce modulul la starea de la încărcarea paginii. */
export function resetSessionForTests() {
  accessToken = null
  status = 'loading'
  refreshInFlight = null
  listeners.clear()
}
