import { screen } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { renderApp } from '../test/render'
import { me, server, sessionBody } from '../test/server'
import { getStatus } from './session'

describe('AuthProvider', () => {
  it('pornire cu cookie valid: persoana e autentificată fără să-și introducă datele', async () => {
    server.use(
      http.post('/auth/refresh', () => HttpResponse.json(sessionBody())),
      http.get('/auth/me', () => HttpResponse.json(me)),
    )

    const { location } = renderApp('/cont')

    expect(await screen.findByRole('heading', { name: `Bună, ${me.displayName}!` })).toBeInTheDocument()
    expect(getStatus()).toBe('authenticated')
    expect(location()).toBe('/cont')
  })

  it('pornire fără cookie: persoana e neautentificată', async () => {
    const { location } = renderApp('/cont')

    expect(await screen.findByRole('heading', { name: 'Autentificare' })).toBeInTheDocument()
    expect(getStatus()).toBe('anonymous')
    expect(location()).toBe('/autentificare?inapoi=%2Fcont')
  })
})
