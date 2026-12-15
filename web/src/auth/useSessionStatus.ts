import { useSyncExternalStore } from 'react'
import { getStatus, subscribe, type SessionStatus } from './session'

/** Starea sesiunii: „loading” până la prima reînnoire, apoi „authenticated” sau „anonymous”. */
export function useSessionStatus(): SessionStatus {
  return useSyncExternalStore(subscribe, getStatus)
}
