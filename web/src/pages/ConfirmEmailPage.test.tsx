import { screen } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { renderApp } from '../test/render'
import { problem, server } from '../test/server'

const USER_ID = '6f1c1c39-6c1a-4a39-9d7b-0c6c9e0c2b11'

describe('/confirmare', () => {
  it('link valid: confirmă o singură dată și oferă autentificarea', async () => {
    const bodies: unknown[] = []
    server.use(
      http.post('/auth/confirm-email', async ({ request }) => {
        bodies.push(await request.json())
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const { user, location } = renderApp(`/confirmare?userId=${USER_ID}&token=abc%2B%2F%3D`)

    expect(await screen.findByRole('heading', { name: 'Cont confirmat' })).toBeInTheDocument()
    expect(bodies).toEqual([{ userId: USER_ID, token: 'abc+/=' }])

    await user.click(screen.getByRole('link', { name: 'Autentifică-te' }))
    expect(location()).toBe('/autentificare')
  })

  it('link invalid sau expirat: spune că linkul nu mai e valid și oferă retrimiterea', async () => {
    server.use(
      http.post('/auth/confirm-email', () =>
        problem(400, 'Linkul de confirmare este invalid, a expirat sau a fost deja folosit.'),
      ),
    )
    renderApp(`/confirmare?userId=${USER_ID}&token=folosit`)

    expect(await screen.findByRole('heading', { name: 'Linkul nu mai e valid' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Retrimite emailul de confirmare' })).toHaveAttribute(
      'href',
      '/retrimite-confirmarea',
    )
  })

  it('link fără parametri: nu trimite nimic la server', async () => {
    let calls = 0
    server.use(
      http.post('/auth/confirm-email', () => {
        calls++
        return new HttpResponse(null, { status: 204 })
      }),
    )
    renderApp(`/confirmare?userId=${USER_ID}`)

    expect(await screen.findByRole('heading', { name: 'Linkul nu mai e valid' })).toBeInTheDocument()
    expect(calls).toBe(0)
  })
})
