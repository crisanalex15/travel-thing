import { Center, Loader } from '@mantine/core'
import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router'
import { useSessionStatus } from './useSessionStatus'
import { loginPath } from './returnPath'

/** Învelește paginile care cer autentificare (design, decizia 7). */
export function RequireAuth({ children }: { children: ReactNode }) {
  const status = useSessionStatus()
  const location = useLocation()

  if (status === 'loading') {
    return (
      <Center h="100vh">
        <Loader aria-label="Se încarcă" />
      </Center>
    )
  }

  if (status === 'anonymous') {
    return <Navigate to={loginPath(location.pathname + location.search)} replace />
  }

  return children
}
