import { Alert, Anchor, Button, Center, Loader, Stack, Text } from '@mantine/core'
import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import { api } from '../api/client'
import { expectOk } from '../api/problems'
import { AuthLayout } from '../components/AuthLayout'

/**
 * Confirmă contul din linkul primit pe email, fără altă acțiune.
 * E o interogare, nu o mutație: cache-ul o rulează o singură dată pentru același link,
 * chiar dacă pagina se randează de două ori (token-ul se poate folosi o singură dată).
 */
export function ConfirmEmailPage() {
  const [params] = useSearchParams()
  const userId = params.get('userId')
  const token = params.get('token')
  const complete = Boolean(userId && token)

  const confirmation = useQuery({
    queryKey: ['confirm-email', userId, token],
    queryFn: async () => {
      await expectOk(api.POST('/auth/confirm-email', { body: { userId: userId!, token: token! } }))
      return true
    },
    enabled: complete,
    retry: false,
    staleTime: Infinity,
    gcTime: Infinity,
  })

  if (complete && confirmation.isPending) {
    return (
      <AuthLayout title="Confirmăm contul…">
        <Center py="md">
          <Loader aria-label="Se confirmă contul" />
        </Center>
      </AuthLayout>
    )
  }

  if (confirmation.isSuccess) {
    return (
      <AuthLayout title="Cont confirmat">
        <Alert color="itinerar" variant="light">
          Emailul tău a fost confirmat. Te poți autentifica acum.
        </Alert>
        <Button component={Link} to="/autentificare" fullWidth>
          Autentifică-te
        </Button>
      </AuthLayout>
    )
  }

  return (
    <AuthLayout title="Linkul nu mai e valid">
      <Stack gap="sm">
        <Alert color="red" variant="light" role="alert">
          Linkul de confirmare este invalid, a expirat sau a fost deja folosit.
        </Alert>
        <Text fz="sm">
          Dacă nu ți-ai confirmat încă contul, îți putem trimite un link nou.{' '}
          <Anchor component={Link} to="/retrimite-confirmarea">
            Retrimite emailul de confirmare
          </Anchor>
        </Text>
        <Anchor component={Link} to="/autentificare" fz="sm">
          Înapoi la autentificare
        </Anchor>
      </Stack>
    </AuthLayout>
  )
}
