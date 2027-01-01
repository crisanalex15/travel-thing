import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterAll, afterEach, beforeAll, beforeEach, vi } from 'vitest'
import { resetSessionForTests } from '../auth/session'
import { server } from './server'

// Ce îi lipsește lui jsdom și folosește Mantine. „Mișcare redusă” e pornită, ca sumele animate
// să apară direct cu valoarea finală; testul animației o oprește pentru el.
Object.defineProperty(window, 'matchMedia', {
  writable: true,
  value: (query: string) => ({
    matches: query === '(prefers-reduced-motion: reduce)',
    media: query,
    onchange: null,
    addListener: () => {},
    removeListener: () => {},
    addEventListener: () => {},
    removeEventListener: () => {},
    dispatchEvent: () => false,
  }),
})

class ResizeObserverStub {
  observe() {}
  unobserve() {}
  disconnect() {}
}
window.ResizeObserver ??= ResizeObserverStub as unknown as typeof ResizeObserver
Element.prototype.scrollIntoView ??= () => {}

beforeAll(() => server.listen({ onUnhandledFrame: 'error' }))

// Testele nu depind de cheile din `.env.local`: fără cheie de hartă, Google nu se încarcă,
// iar căutarea locurilor e cea falsă dată prin `renderApp`.
beforeEach(() => vi.stubEnv('VITE_GOOGLE_MAPS_API_KEY', ''))

afterEach(() => {
  cleanup()
  server.resetHandlers()
  resetSessionForTests()
  vi.unstubAllEnvs()
  vi.unstubAllGlobals()
  Reflect.deleteProperty(window, 'google')
  localStorage.clear()
})

afterAll(() => server.close())
