import { useQuery } from '@tanstack/react-query'
import { api } from './client'
import { expectOk } from './problems'

export const ME_QUERY_KEY = ['me'] as const

/** Contul persoanei autentificate (GET /auth/me). */
export function useMe() {
  return useQuery({
    queryKey: ME_QUERY_KEY,
    queryFn: () => expectOk(api.GET('/auth/me')),
  })
}
