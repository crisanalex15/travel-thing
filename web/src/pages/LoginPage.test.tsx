import { screen } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { describe, expect, it, vi } from 'vitest'
import { getAccessToken } from '../auth/session'
import { renderApp } from '../test/render'
import { me, problem, server, sessionBody } from '../test/server'

async function login(user: ReturnType<typeof renderApp>['user'], email = me.email, password = 'parola-buna-123') {
  await screen.findByRole('heading', { name: 'Autentificare' })
  await user.type(screen.getByLabelText(/^Email/), email)
  await user.type(screen.getByLabelText(/^Parolă/), password)
  await user.click(screen.getByRole('button', { name: 'Autentifică-te' }))
}

describe('/autentificare cu email și parolă', () => {
  it('autentificare reușită: trimite clientType „web” și duce la pagina cerută', async () => {
    let body: unknown
    server.use(
      http.post('/auth/login', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(sessionBody('din-login'))
      }),
    )
    const { user, location } = renderApp('/autentificare?inapoi=%2Fcalatorii%2F3')

    await login(user)

    // /calatorii/3 nu există încă, deci ajunge pe pagina „nu există”, dar la adresa cerută.
    expect(await screen.findByRole('heading', { name: 'Pagina nu există' })).toBeInTheDocument()
    expect(location()).toBe('/calatorii/3')
    expect(body).toEqual({ email: me.email, password: 'parola-buna-123', clientType: 'web' })
    expect(getAccessToken()).toBe('din-login')
  })

  it('autentificare reușită fără pagină cerută: ajunge la start', async () => {
    server.use(
      http.post('/auth/login', () => HttpResponse.json(sessionBody())),
      http.get('/auth/me', () => HttpResponse.json(me)),
    )
    const { user, location } = renderApp('/autentificare')

    await login(user)

    expect(await screen.findByRole('heading', { name: 'Planifică un drum' })).toBeInTheDocument()
    expect(await screen.findByRole('link', { name: 'Contul meu' })).toBeInTheDocument()
    expect(location()).toBe('/')
  })

  it('date greșite: un singur mesaj generic', async () => {
    server.use(http.post('/auth/login', () => problem(401, 'Email sau parolă greșită.')))
    const { user } = renderApp('/autentificare')

    await login(user, me.email, 'gresita-1234')

    expect(await screen.findByRole('alert')).toHaveTextContent('Email sau parolă greșită.')
    expect(screen.getByRole('heading', { name: 'Autentificare' })).toBeInTheDocument()
  })

  it('email neconfirmat: spune asta și oferă retrimiterea confirmării', async () => {
    server.use(
      http.post('/auth/login', () =>
        problem(403, 'Emailul nu este confirmat.', {
          detail: 'Deschide linkul din emailul de confirmare sau cere retrimiterea lui.',
        }),
      ),
    )
    const { user } = renderApp('/autentificare')

    await login(user)

    expect(await screen.findByRole('alert')).toHaveTextContent('Emailul nu este confirmat.')
    expect(screen.getByRole('link', { name: 'Retrimite emailul de confirmare' })).toHaveAttribute(
      'href',
      `/retrimite-confirmarea?email=${encodeURIComponent(me.email)}`,
    )
  })

  it('cont blocat temporar: minutele de așteptare, rotunjite în sus', async () => {
    server.use(
      http.post('/auth/login', () =>
        problem(
          429,
          'Prea multe încercări eșuate.',
          { detail: 'Autentificarea cu parolă pe acest cont e blocată temporar.' },
          { 'Retry-After': '601' },
        ),
      ),
    )
    const { user } = renderApp('/autentificare')

    await login(user)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Prea multe încercări eșuate. Încearcă din nou peste 11 minute.',
    )
  })

  it('câmpurile goale nu pleacă la server', async () => {
    const { user } = renderApp('/autentificare')

    await screen.findByRole('heading', { name: 'Autentificare' })
    await user.click(screen.getByRole('button', { name: 'Autentifică-te' }))

    expect(await screen.findByText('Adresa de email este obligatorie.')).toBeInTheDocument()
    expect(screen.getByText('Parola este obligatorie.')).toBeInTheDocument()
  })
})

describe('/autentificare cu Google', () => {
  function stubGoogle() {
    const google = {
      initialize: vi.fn(),
      renderButton: vi.fn((parent: HTMLElement) => {
        parent.innerHTML = '<div role="button">Continuă cu Google</div>'
      }),
    }
    Object.assign(window, { google: { accounts: { id: google } } })
    vi.stubEnv('VITE_GOOGLE_CLIENT_ID', 'client-web.apps.googleusercontent.com')
    /** Ce face Google după ce persoana își alege contul. */
    const chooseAccount = (credential: string) => {
      const config = google.initialize.mock.calls[0]?.[0] as { callback: (r: { credential: string }) => void }
      config.callback({ credential })
    }
    return { google, chooseAccount }
  }

  it('butonul Google apare deasupra formularului, inițializat cu client ID-ul', async () => {
    const { google } = stubGoogle()
    renderApp('/autentificare')

    const button = await screen.findByRole('button', { name: 'Continuă cu Google' })
    const emailInput = screen.getByLabelText(/^Email/)

    expect(button.compareDocumentPosition(emailInput) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(google.initialize).toHaveBeenCalledWith(
      expect.objectContaining({ client_id: 'client-web.apps.googleusercontent.com' }),
    )
    expect(google.renderButton).toHaveBeenCalledWith(
      expect.any(HTMLElement),
      expect.objectContaining({ text: 'continue_with', locale: 'ro' }),
    )
  })

  it('autentificare reușită cu Google: trimite ID token-ul și duce la pagina cerută', async () => {
    const { chooseAccount } = stubGoogle()
    let body: unknown
    server.use(
      http.post('/auth/google', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(sessionBody('din-google'))
      }),
    )
    const { location } = renderApp('/autentificare?inapoi=%2Fcalatorii')
    await screen.findByRole('button', { name: 'Continuă cu Google' })

    chooseAccount('id-token-google')

    expect(await screen.findByRole('heading', { name: 'Pagina nu există' })).toBeInTheDocument()
    expect(location()).toBe('/calatorii')
    expect(body).toEqual({ idToken: 'id-token-google', clientType: 'web' })
    expect(getAccessToken()).toBe('din-google')
  })

  it('Google refuzat de server: mesajul serverului, iar formularul rămâne disponibil', async () => {
    const { chooseAccount } = stubGoogle()
    server.use(
      http.post('/auth/google', () =>
        problem(403, 'Emailul contului Google nu este verificat.', {
          detail: 'Verifică adresa de email în contul Google sau intră cu email și parolă.',
        }),
      ),
    )
    renderApp('/autentificare')
    await screen.findByRole('button', { name: 'Continuă cu Google' })

    chooseAccount('id-token-neverificat')

    expect(await screen.findByRole('alert')).toHaveTextContent('Emailul contului Google nu este verificat.')
    expect(screen.queryByRole('link', { name: 'Retrimite emailul de confirmare' })).not.toBeInTheDocument()
    expect(screen.getByLabelText(/^Email/)).toBeEnabled()
    expect(screen.getByRole('button', { name: 'Autentifică-te' })).toBeEnabled()
  })

  it('fără client ID Google: butonul lipsește, iar formularul merge', async () => {
    vi.stubEnv('VITE_GOOGLE_CLIENT_ID', '')
    server.use(http.post('/auth/login', () => HttpResponse.json(sessionBody())), http.get('/auth/me', () => HttpResponse.json(me)))
    const { user } = renderApp('/autentificare')

    await screen.findByRole('heading', { name: 'Autentificare' })
    expect(screen.queryByTestId('google-button')).not.toBeInTheDocument()
    expect(screen.queryByText('sau cu email și parolă')).not.toBeInTheDocument()

    await login(user)
    expect(await screen.findByRole('link', { name: 'Contul meu' })).toBeInTheDocument()
  })
})
