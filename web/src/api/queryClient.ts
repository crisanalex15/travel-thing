import { QueryClient } from '@tanstack/react-query'

export function createQueryClient() {
  return new QueryClient({
    defaultOptions: {
      // 401 se rezolvă în middleware (reînnoire și repetare), iar celelalte erori nu trec la o nouă încercare.
      queries: { retry: false, refetchOnWindowFocus: false },
      mutations: { retry: false },
    },
  })
}
