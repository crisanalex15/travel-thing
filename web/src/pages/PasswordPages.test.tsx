import { screen } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { renderApp } from '../test/render'
import { problem, server } from '../test/server'

const USER_ID = '6f1c1c39-6c1a-4a39-9d7b-0c6c9e0c2b11'

describe('/parola-uitata', () => {
  it('cerere de link: același mesaj, indiferent dacă adresa are cont', async () => {
    let body: unknown
    server.use(
      http.post('/auth/forgot-password', async ({ request }) => {
        body = await request.json()
        return new HttpResponse(null, { status: 202 })
      }),
    )
    const { user } = renderApp('/parola-uitata')

    await screen.findByRole('heading', { name: 'Ai uitat parola?' })
    await user.type(screen.getByLabelText(/^Email/), ' ana@example.com ')
    await user.click(screen.getByRole('button', { name: 'Trimite linkul' }))

    expect(await screen.findByText(/are cont, ți-am trimis un link de resetare/)).toBeInTheDocument()
    expect(body).toEqual({ email: 'ana@example.com' })
  })
})

describe('/resetare', () => {
  const link = `/resetare?userId=${USER_ID}&token=tok%2B1`

  it('parolă nouă setată: confirmă, spune că sesiunile s-au închis și oferă autentificarea', async () => {
    let body: unknown
    server.use(
      http.post('/auth/reset-password', async ({ request }) => {
        body = await request.json()
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const { user } = renderApp(link)

    await screen.findByRole('heading', { name: 'Alege o parolă nouă' })
    await user.type(screen.getByLabelText(/^Parola nouă/), 'parola-noua-123')
    await user.click(screen.getByRole('button', { name: 'Salvează parola' }))

    expect(await screen.findByRole('heading', { name: 'Parolă schimbată' })).toBeInTheDocument()
    expect(screen.getByText(/toate sesiunile tale au fost închise/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Autentifică-te cu parola nouă' })).toHaveAttribute('href', '/autentificare')
    expect(body).toEqual({ userId: USER_ID, token: 'tok+1', newPassword: 'parola-noua-123' })
  })

  it('parola prea scurtă nu pleacă la server', async () => {
    const { user } = renderApp(link)

    await screen.findByRole('heading', { name: 'Alege o parolă nouă' })
    await user.type(screen.getByLabelText(/^Parola nouă/), 'scurta')
    await user.click(screen.getByRole('button', { name: 'Salvează parola' }))

    expect(await screen.findByText('Parola trebuie să aibă cel puțin 10 caractere.')).toBeInTheDocument()
  })

  it('erorile de parolă de la server apar lângă câmp', async () => {
    server.use(
      http.post('/auth/reset-password', () =>
        HttpResponse.json(
          { status: 400, title: 'One or more validation errors occurred.', errors: { newPassword: ['Parola e prea simplă.'] } },
          { status: 400 },
        ),
      ),
    )
    const { user } = renderApp(link)

    await screen.findByRole('heading', { name: 'Alege o parolă nouă' })
    await user.type(screen.getByLabelText(/^Parola nouă/), 'parola-noua-123')
    await user.click(screen.getByRole('button', { name: 'Salvează parola' }))

    expect(await screen.findByText('Parola e prea simplă.')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Alege o parolă nouă' })).toBeInTheDocument()
  })

  it('link de resetare invalid: spune că nu mai e valid și oferă un link nou', async () => {
    server.use(
      http.post('/auth/reset-password', () =>
        problem(400, 'Linkul de resetare este invalid, a expirat sau a fost deja folosit.'),
      ),
    )
    const { user } = renderApp(link)

    await screen.findByRole('heading', { name: 'Alege o parolă nouă' })
    await user.type(screen.getByLabelText(/^Parola nouă/), 'parola-noua-123')
    await user.click(screen.getByRole('button', { name: 'Salvează parola' }))

    expect(await screen.findByRole('heading', { name: 'Linkul nu mai e valid' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Cere un link nou' })).toHaveAttribute('href', '/parola-uitata')
  })

  it('link incomplet: nu mai e valid, fără formular', async () => {
    renderApp(`/resetare?userId=${USER_ID}`)

    expect(await screen.findByRole('heading', { name: 'Linkul nu mai e valid' })).toBeInTheDocument()
    expect(screen.queryByLabelText(/^Parola nouă/)).not.toBeInTheDocument()
  })
})
