import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderApp } from './test/render'

describe('aplicația', () => {
  it('pagina de start: planificarea, fără autentificare, cu link spre autentificare', async () => {
    const { location } = renderApp('/')

    expect(await screen.findByRole('heading', { name: 'Planifică un drum' })).toBeInTheDocument()
    expect(await screen.findByRole('link', { name: 'Autentificare' })).toHaveAttribute('href', '/autentificare')
    expect(location()).toBe('/')
  })

  it('pagina contului cere autentificare', async () => {
    const { location } = renderApp('/cont')

    expect(await screen.findByRole('heading', { name: 'Autentificare' })).toBeInTheDocument()
    expect(location()).toBe('/autentificare?inapoi=%2Fcont')
  })

  it.each([
    ['/inregistrare', 'Creează un cont'],
    ['/retrimite-confirmarea', 'Retrimite confirmarea'],
    ['/parola-uitata', 'Ai uitat parola?'],
    ['/confirmare', 'Linkul nu mai e valid'],
    ['/resetare', 'Linkul nu mai e valid'],
    ['/nu-exista', 'Pagina nu există'],
  ])('ruta %s se deschide', async (path, heading) => {
    renderApp(path)
    expect(await screen.findByRole('heading', { name: heading })).toBeInTheDocument()
  })
})
