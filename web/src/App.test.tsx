import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderApp } from './test/render'

describe('aplicația', () => {
  it('se randează și duce persoana neautentificată la autentificare', async () => {
    const { location } = renderApp('/')

    expect(await screen.findByRole('heading', { name: 'Autentificare' })).toBeInTheDocument()
    expect(location()).toBe('/autentificare')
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
