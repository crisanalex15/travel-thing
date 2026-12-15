import { Alert } from '@mantine/core'
import type { ReactNode } from 'react'

/** Mesajul general de eroare, deasupra formularului. */
export function ProblemAlert({ message, children }: { message: string | null | undefined; children?: ReactNode }) {
  if (!message) return null
  return (
    <Alert color="red" variant="light" role="alert">
      {message}
      {children}
    </Alert>
  )
}
