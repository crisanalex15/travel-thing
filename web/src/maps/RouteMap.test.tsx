import { MantineProvider } from '@mantine/core'
import { render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { theme } from '../theme'
import { markerLabel } from './markers'
import { RouteMap } from './RouteMap'

describe('RouteMap', () => {
  it('fără cheie: spune că harta nu e configurată', () => {
    vi.stubEnv('VITE_GOOGLE_MAPS_API_KEY', '')

    render(
      <MantineProvider theme={theme}>
        <RouteMap points={[]} />
      </MantineProvider>,
    )

    expect(screen.getByText('Harta nu e configurată')).toBeInTheDocument()
  })

  it.each([
    [0, 4, 'P'],
    [1, 4, '1'],
    [2, 4, '2'],
    [3, 4, 'S'],
  ])('markerul %i din %i are eticheta %s', (index, count, label) => {
    expect(markerLabel(index, count)).toBe(label)
  })
})
