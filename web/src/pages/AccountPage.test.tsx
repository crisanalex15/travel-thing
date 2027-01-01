import { screen } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { getAccessToken, getStatus, refreshOnce } from '../auth/session'
import { renderApp } from '../test/render'
import { me, server, sessionBody, sessionEnded } from '../test/server'

/** Un backend cu o sesiune web: cookie-ul de refresh e valid până la deconectare. */
function backendWithSession() {
  const state = { cookie: true, logoutAllCalls: 0, logoutAuthorization: null as string | null }
  server.use(
    http.post('/auth/refresh', () => (state.cookie ? HttpResponse.json(sessionBody()) : sessionEnded())),
    http.get('/auth/me', () => HttpResponse.json(me)),
    http.post('/auth/logout', ({ request }) => {
      state.logoutAuthorization = request.headers.get('Authorization')
      state.cookie = false
      return new HttpResponse(null, { status: 204 })
    }),
    http.post('/auth/logout-all', ({ request }) => {
      state.logoutAllCalls++
      if (request.headers.get('Authorization') !== `Bearer ${sessionBody().accessToken}`) {
        return new HttpResponse(null, { status: 401 })
      }
      state.cookie = false
      return new HttpResponse(null, { status: 204 })
    }),
  )
  return state
}

describe('pagina contului (/cont)', () => {
  it('afișează numele și emailul contului', async () => {
    backendWithSession()
    renderApp('/cont')

    expect(await screen.findByRole('heading', { name: `Bună, ${me.displayName}!` })).toBeInTheDocument()
    expect(screen.getByText(me.email)).toBeInTheDocument()
  })

  it('deconectare: uită token-ul, duce la planificare, iar o repornire găsește persoana neautentificată', async () => {
    const backend = backendWithSession()
    const { user, location } = renderApp('/cont')

    await screen.findByRole('heading', { name: `Bună, ${me.displayName}!` })
    await user.click(screen.getByRole('button', { name: 'Deconectare' }))

    expect(await screen.findByRole('link', { name: 'Autentificare' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Planifică un drum' })).toBeInTheDocument()
    expect(location()).toBe('/')
    expect(getAccessToken()).toBeNull()
    expect(backend.cookie).toBe(false)
    expect(backend.logoutAuthorization).toBeNull()

    // „Reîncărcarea”: sesiunea se reia din cookie, care nu mai e valid.
    expect(await refreshOnce()).toBe(false)
    expect(getStatus()).toBe('anonymous')
  })

  it('deconectare de pe toate dispozitivele: cererea pleacă cu token-ul, apoi persoana ajunge la planificare', async () => {
    const backend = backendWithSession()
    const { user, location } = renderApp('/cont')

    await screen.findByRole('heading', { name: `Bună, ${me.displayName}!` })
    await user.click(screen.getByRole('button', { name: 'Deconectare de pe toate dispozitivele' }))

    expect(await screen.findByRole('link', { name: 'Autentificare' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Planifică un drum' })).toBeInTheDocument()
    expect(location()).toBe('/')
    expect(backend.logoutAllCalls).toBe(1)
    expect(getStatus()).toBe('anonymous')
  })
})
