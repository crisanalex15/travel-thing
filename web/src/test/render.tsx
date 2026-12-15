import { render } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { AppProviders } from '../App'
import { routes } from '../routes'

/** Randează aplicația întreagă la adresa dată, cu un router în memorie. */
export function renderApp(path = '/') {
  const router = createMemoryRouter(routes, { initialEntries: [path] })
  const user = userEvent.setup()
  const view = render(
    <AppProviders>
      <RouterProvider router={router} />
    </AppProviders>,
  )
  const location = () => router.state.location.pathname + router.state.location.search
  return { ...view, router, user, location }
}
