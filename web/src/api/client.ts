import createClient, { type Middleware } from 'openapi-fetch'
import { getAccessToken, refreshOnce } from '../auth/session'
import type { components, paths } from './schema'

export type Schemas = components['schemas']

/** Rutele /auth/* sunt publice, cu excepția acestora, care cer token-ul de acces. */
const AUTHORIZED_AUTH_PATHS = new Set(['/auth/me', '/auth/logout-all'])

function needsAccessToken(schemaPath: string) {
  return !schemaPath.startsWith('/auth/') || AUTHORIZED_AUTH_PATHS.has(schemaPath)
}

function withBearer(request: Request, token: string) {
  request.headers.set('Authorization', `Bearer ${token}`)
  return request
}

// Copia fiecărei cereri, ca s-o putem repeta după reînnoire (corpul unei cereri se poate citi o singură dată).
const pending = new Map<string, { retry: Request; token: string | null }>()

const sessionMiddleware: Middleware = {
  onRequest({ request, schemaPath, id }) {
    if (!needsAccessToken(schemaPath)) {
      return undefined
    }

    const token = getAccessToken()
    if (token) {
      withBearer(request, token)
    }
    pending.set(id, { retry: request.clone(), token })
    return request
  },

  async onResponse({ response, schemaPath, id }) {
    const sent = pending.get(id)
    pending.delete(id)
    if (!sent || response.status !== 401 || !needsAccessToken(schemaPath)) {
      return undefined
    }

    // Altă cerere a reînnoit deja sesiunea între timp: repetăm direct, fără o reînnoire nouă.
    const current = getAccessToken()
    const renewed = current !== null && current !== sent.token ? true : await refreshOnce()
    const token = getAccessToken()
    if (!renewed || !token) {
      // Sesiunea s-a încheiat: starea e acum „anonymous”, iar RequireAuth duce persoana la autentificare.
      return response
    }

    return fetch(withBearer(sent.retry, token))
  },
}

export const api = createClient<paths>({
  // Adresă relativă la pagina curentă: în dezvoltare trece prin proxy-ul Vite.
  baseUrl: typeof location === 'undefined' ? '' : location.origin,
  credentials: 'same-origin',
  // Citit la fiecare cerere, nu la încărcarea modulului (în teste, MSW înlocuiește fetch după import).
  fetch: (request) => fetch(request),
})

api.use(sessionMiddleware)
