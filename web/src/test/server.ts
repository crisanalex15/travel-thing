import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'

export const ACCESS_TOKEN = 'token-acces-1'

/** Răspunsul de sesiune, ca la /auth/login, /auth/google și /auth/refresh pentru web. */
export function sessionBody(accessToken = ACCESS_TOKEN) {
  return {
    accessToken,
    accessTokenExpiresAt: '2026-12-15T12:15:00Z',
    refreshToken: null,
    refreshTokenExpiresAt: '2027-01-14T12:00:00Z',
  }
}

export function problem(status: number, title: string, extra: Record<string, unknown> = {}, headers?: HeadersInit) {
  return HttpResponse.json({ status, title, ...extra }, { status, headers: { 'Content-Type': 'application/problem+json', ...headers } })
}

export const sessionEnded = () => problem(401, 'Sesiunea a expirat sau nu mai este validă.')

export const me = { id: '6f1c1c39-6c1a-4a39-9d7b-0c6c9e0c2b11', email: 'ana@example.com', displayName: 'Ana Popescu' }

// Implicit: fără cookie de refresh, deci persoana pornește neautentificată.
export const server = setupServer(http.post('/auth/refresh', sessionEnded))
