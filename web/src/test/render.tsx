import { render } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { createMemoryRouter } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import { AppProviders } from '../App'
import { PlaceSearchContext, type PlaceSearch } from '../maps/places'
import { routes } from '../routes'

/**
 * Randează aplicația întreagă la adresa dată, cu un router în memorie.
 * `placeSearch` înlocuiește căutarea Google (în teste nu există cheie de hartă).
 */
export function renderApp(path = '/', { placeSearch = null }: { placeSearch?: PlaceSearch | null } = {}) {
  const router = createMemoryRouter(routes, { initialEntries: [path] })
  const user = userEvent.setup()
  const view = render(
    <AppProviders env="test">
      <PlaceSearchContext value={placeSearch}>
        <RouterProvider router={router} />
      </PlaceSearchContext>
    </AppProviders>,
  )
  const location = () => router.state.location.pathname + router.state.location.search
  return { ...view, router, user, location }
}
