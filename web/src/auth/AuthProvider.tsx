import { useQueryClient } from '@tanstack/react-query'
import { useEffect, type ReactNode } from 'react'
import { getStatus, refreshOnce, subscribe } from './session'

/**
 * Reia sesiunea la pornire, din cookie-ul de refresh. Când o sesiune se încheie,
 * golește cache-ul de interogări, ca datele contului să nu rămână în memorie.
 */
export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()

  useEffect(() => {
    if (getStatus() === 'loading') {
      void refreshOnce()
    }
  }, [])

  useEffect(() => {
    let previous = getStatus()
    return subscribe(() => {
      const current = getStatus()
      // Doar la încheierea unei sesiuni: la pornirea fără cookie, cache-ul are interogări publice în curs
      // (de exemplu confirmarea emailului), care nu trebuie șterse.
      if (previous === 'authenticated' && current === 'anonymous') {
        queryClient.clear()
      }
      previous = current
    })
  }, [queryClient])

  return children
}
