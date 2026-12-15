import { Anchor, Button, Center, Divider, Group, Loader, PasswordInput, Stack, Text, TextInput } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useMutation } from '@tanstack/react-query'
import { Link, Navigate, useSearchParams } from 'react-router'
import { api } from '../api/client'
import { expectOk, problemOf } from '../api/problems'
import { useSessionStatus } from '../auth/useSessionStatus'
import { GoogleButton } from '../auth/GoogleButton'
import { googleClientId } from '../auth/googleClientId'
import { RETURN_PARAM, safeReturnPath } from '../auth/returnPath'
import { startSession } from '../auth/session'
import { AuthLayout } from '../components/AuthLayout'
import { ProblemAlert } from '../components/ProblemAlert'
import { validateEmail, validateRequired } from './validation'

export function LoginPage() {
  const status = useSessionStatus()
  const [params] = useSearchParams()
  const returnTo = safeReturnPath(params.get(RETURN_PARAM))

  const form = useForm({
    mode: 'uncontrolled',
    initialValues: { email: '', password: '' },
    validate: { email: validateEmail, password: validateRequired('Parola este obligatorie.') },
  })

  const login = useMutation({
    mutationFn: async (values: { email: string; password: string }) => {
      const session = await expectOk(
        api.POST('/auth/login', { body: { email: values.email.trim(), password: values.password, clientType: 'web' } }),
      )
      if (session) startSession(session.accessToken)
    },
  })

  const google = useMutation({
    mutationFn: async (idToken: string) => {
      const session = await expectOk(api.POST('/auth/google', { body: { idToken, clientType: 'web' } }))
      if (session) startSession(session.accessToken)
    },
  })

  // Persoana autentificată (inclusiv imediat după login) merge la pagina cerută sau la start.
  if (status === 'authenticated') {
    return <Navigate to={returnTo} replace />
  }

  if (status === 'loading') {
    return (
      <Center h="100vh">
        <Loader aria-label="Se încarcă" />
      </Center>
    )
  }

  const active = google.isError ? google : login.isError ? login : null
  const problem = active ? problemOf(active.error) : null
  const emailNotConfirmed = active === login && problem?.status === 403

  return (
    <AuthLayout title="Autentificare" subtitle="Intră în cont ca să-ți salvezi călătoriile și cheltuielile.">
      {googleClientId() ? (
        <>
          <GoogleButton
            onCredential={(credential) => {
              login.reset()
              google.mutate(credential)
            }}
          />
          <Divider label="sau cu email și parolă" labelPosition="center" />
        </>
      ) : null}

      <form
        onSubmit={form.onSubmit((values) => {
          google.reset()
          login.mutate(values)
        })}
        noValidate
      >
        <Stack gap="sm">
          <ProblemAlert message={problem?.message}>
            {emailNotConfirmed ? (
              <>
                {' '}
                <Anchor
                  component={Link}
                  to={`/retrimite-confirmarea?email=${encodeURIComponent(form.getValues().email.trim())}`}
                  fz="sm"
                >
                  Retrimite emailul de confirmare
                </Anchor>
              </>
            ) : null}
          </ProblemAlert>
          <TextInput
            label="Email"
            type="email"
            autoComplete="email"
            required
            key={form.key('email')}
            {...form.getInputProps('email')}
          />
          <PasswordInput
            label="Parolă"
            autoComplete="current-password"
            required
            key={form.key('password')}
            {...form.getInputProps('password')}
          />
          <Group justify="flex-end">
            <Anchor component={Link} to="/parola-uitata" fz="sm">
              Ai uitat parola?
            </Anchor>
          </Group>
          <Button type="submit" loading={login.isPending || google.isPending} fullWidth>
            Autentifică-te
          </Button>
        </Stack>
      </form>

      <Text fz="sm" ta="center">
        Nu ai cont?{' '}
        <Anchor component={Link} to="/inregistrare">
          Creează unul
        </Anchor>
      </Text>
    </AuthLayout>
  )
}
