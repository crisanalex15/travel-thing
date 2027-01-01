import { MantineProvider } from '@mantine/core'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { describe, expect, it } from 'vitest'
import { theme } from '../theme'
import type { RouteView } from './routeLegs'
import { RouteViewToggle } from './RouteViewToggle'

function Harness({ onView }: { onView: (view: RouteView) => void }) {
  const [view, setView] = useState<RouteView>('traseul')
  return (
    <RouteViewToggle
      value={view}
      onChange={(next) => {
        setView(next)
        onView(next)
      }}
    />
  )
}

describe('comutatorul Traseul | Dus | Întors', () => {
  it('pornește pe Traseul și trece pe Dus, apoi pe Întors', async () => {
    const user = userEvent.setup()
    const views: RouteView[] = []
    render(
      <MantineProvider theme={theme} env="test">
        <Harness onView={(view) => views.push(view)} />
      </MantineProvider>,
    )

    expect(screen.getByRole('radio', { name: 'Traseul' })).toBeChecked()
    await user.click(screen.getByRole('radio', { name: 'Dus' }))
    await user.click(screen.getByRole('radio', { name: 'Întors' }))

    expect(views).toEqual(['dus', 'intors'])
    expect(screen.getByRole('radio', { name: 'Întors' })).toBeChecked()
  })
})
