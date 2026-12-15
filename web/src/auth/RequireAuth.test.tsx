import { screen } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { renderApp } from '../test/render'
import { me, server, sessionBody } from '../test/server'
import { loginPath, safeReturnPath } from './returnPath'

describe('RequireAuth', () => {
  it('pagină protejată fără autentificare: autentificare, apoi înapoi la pagina de start', async () => {
    server.use(
      http.post('/auth/login', () => HttpResponse.json(sessionBody())),
      http.get('/auth/me', () => HttpResponse.json(me)),
    )
    const { user, location } = renderApp('/')

    await screen.findByRole('heading', { name: 'Autentificare' })
    expect(location()).toBe('/autentificare')
    await user.type(screen.getByLabelText(/^Email/), me.email)
    await user.type(screen.getByLabelText(/^Parolă/), 'parola-buna-123')
    await user.click(screen.getByRole('button', { name: 'Autentifică-te' }))

    expect(await screen.findByRole('heading', { name: `Bună, ${me.displayName}!` })).toBeInTheDocument()
    expect(location()).toBe('/')
  })

  it('persoana autentificată care deschide /autentificare ajunge pe /', async () => {
    server.use(
      http.post('/auth/refresh', () => HttpResponse.json(sessionBody())),
      http.get('/auth/me', () => HttpResponse.json(me)),
    )
    const { location } = renderApp('/autentificare')

    await screen.findByRole('heading', { name: `Bună, ${me.displayName}!` })
    expect(location()).toBe('/')
  })

  it('după autentificare, nu urmează un „inapoi” spre alt site', async () => {
    server.use(
      http.post('/auth/refresh', () => HttpResponse.json(sessionBody())),
      http.get('/auth/me', () => HttpResponse.json(me)),
    )
    const { location } = renderApp('/autentificare?inapoi=//evil.example')

    await screen.findByRole('heading', { name: `Bună, ${me.displayName}!` })
    expect(location()).toBe('/')
  })
})

describe('căile de întoarcere', () => {
  it.each([
    [null, '/'],
    ['', '/'],
    ['/', '/'],
    ['/calatorii/3?tab=cost', '/calatorii/3?tab=cost'],
    ['//evil.example', '/'],
    ['/\\evil.example', '/'],
    ['https://evil.example', '/'],
    ['javascript:alert(1)', '/'],
  ])('safeReturnPath(%s) = %s', (value, expected) => {
    expect(safeReturnPath(value)).toBe(expected)
  })

  it('loginPath pune „inapoi” doar pentru alte pagini decât cea de start', () => {
    expect(loginPath('/')).toBe('/autentificare')
    expect(loginPath('/calatorii/3')).toBe('/autentificare?inapoi=%2Fcalatorii%2F3')
  })
})
