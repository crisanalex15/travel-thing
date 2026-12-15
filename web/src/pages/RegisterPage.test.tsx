import { screen } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { getStatus } from '../auth/session'
import { renderApp } from '../test/render'
import { server } from '../test/server'

async function fill(user: ReturnType<typeof renderApp>['user'], password: string) {
  await screen.findByRole('heading', { name: 'Creează un cont' })
  await user.type(screen.getByLabelText(/^Email/), 'ana@example.com')
  await user.type(screen.getByLabelText(/^Nume afișat/), 'Ana')
  await user.type(screen.getByLabelText(/^Parolă/), password)
  await user.click(screen.getByRole('button', { name: 'Creează contul' }))
}

describe('/inregistrare', () => {
  it('înregistrare trimisă: cere verificarea emailului și nu autentifică', async () => {
    let body: unknown
    server.use(
      http.post('/auth/register', async ({ request }) => {
        body = await request.json()
        return new HttpResponse(null, { status: 202 })
      }),
    )
    const { user } = renderApp('/inregistrare')

    await fill(user, 'parola-lunga-1')

    expect(await screen.findByRole('heading', { name: 'Verifică-ți emailul' })).toBeInTheDocument()
    expect(screen.getByText('ana@example.com')).toBeInTheDocument()
    expect(body).toEqual({ email: 'ana@example.com', displayName: 'Ana', password: 'parola-lunga-1' })
    expect(getStatus()).toBe('anonymous')
  })

  it('parolă prea scurtă: eroarea apare lângă câmp, iar formularul nu pleacă', async () => {
    let sent = false
    server.use(
      http.post('/auth/register', () => {
        sent = true
        return new HttpResponse(null, { status: 202 })
      }),
    )
    const { user } = renderApp('/inregistrare')

    await fill(user, 'scurta')

    expect(await screen.findByText('Parola trebuie să aibă cel puțin 10 caractere.')).toBeInTheDocument()
    expect(sent).toBe(false)
  })

  it('eroare de validare de la server: fiecare eroare lângă câmpul ei', async () => {
    server.use(
      http.post('/auth/register', () =>
        HttpResponse.json(
          {
            title: 'One or more validation errors occurred.',
            status: 400,
            errors: {
              Password: ['Parola trebuie să conțină cel puțin o cifră.'],
              DisplayName: ['Numele afișat poate avea cel mult 100 de caractere.'],
            },
          },
          { status: 400 },
        ),
      ),
    )
    const { user } = renderApp('/inregistrare')

    await fill(user, 'parola-fara-cifre')

    expect(await screen.findByText('Parola trebuie să conțină cel puțin o cifră.')).toBeInTheDocument()
    expect(screen.getByText('Numele afișat poate avea cel mult 100 de caractere.')).toBeInTheDocument()
    expect(screen.getByLabelText(/^Nume afișat/)).toHaveAttribute('aria-invalid', 'true')
  })
})

describe('/retrimite-confirmarea', () => {
  it('cerere de retrimitere: același mesaj, indiferent de adresă', async () => {
    let body: unknown
    server.use(
      http.post('/auth/resend-confirmation', async ({ request }) => {
        body = await request.json()
        return new HttpResponse(null, { status: 202 })
      }),
    )
    const { user } = renderApp('/retrimite-confirmarea?email=ana%40example.com')

    await screen.findByRole('heading', { name: 'Retrimite confirmarea' })
    expect(screen.getByLabelText(/^Email/)).toHaveValue('ana@example.com')
    await user.click(screen.getByRole('button', { name: 'Retrimite emailul' }))

    expect(await screen.findByText(/Dacă există un cont neconfirmat pe adresa/)).toBeInTheDocument()
    expect(body).toEqual({ email: 'ana@example.com' })
  })
})
