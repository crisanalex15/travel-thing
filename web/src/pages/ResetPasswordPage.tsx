import { Alert, Anchor, Button, PasswordInput, Stack, Text } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useMutation } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import { api } from '../api/client'
import { expectOk, problemOf } from '../api/problems'
import { endSession, getStatus } from '../auth/session'
import { AuthLayout } from '../components/AuthLayout'
import { MIN_PASSWORD_LENGTH, validatePassword } from './validation'

function InvalidLink() {
  return (
    <AuthLayout title="Linkul nu mai e valid">
      <Stack gap="sm">
        <Alert color="red" variant="light" role="alert">
          Linkul de resetare este invalid, a expirat sau a fost deja folosit.
        </Alert>
        <Text fz="sm">
          <Anchor component={Link} to="/parola-uitata">
            Cere un link nou
          </Anchor>
        </Text>
      </Stack>
    </AuthLayout>
  )
}

export function ResetPasswordPage() {
  const [params] = useSearchParams()
  const userId = params.get('userId')
  const token = params.get('token')

  const form = useForm({
    mode: 'uncontrolled',
    initialValues: { password: '' },
    validate: { password: validatePassword },
  })

  const reset = useMutation({
    mutationFn: ({ password }: { password: string }) =>
      expectOk(
        api.POST('/auth/reset-password', { body: { userId: userId!, token: token!, newPassword: password } }),
        ['password'],
        { newPassword: 'password' },
      ),
    onSuccess: () => {
      // Serverul a închis toate sesiunile, inclusiv pe aceasta.
      if (getStatus() === 'authenticated') endSession()
    },
    onError: (error) => form.setErrors(problemOf(error).fieldErrors),
  })

  if (!userId || !token) {
    return <InvalidLink />
  }

  if (reset.isSuccess) {
    return (
      <AuthLayout title="Parolă schimbată">
        <Alert color="itinerar" variant="light">
          Parola a fost schimbată. Din motive de siguranță, toate sesiunile tale au fost închise, pe toate dispozitivele.
        </Alert>
        <Button component={Link} to="/autentificare" fullWidth>
          Autentifică-te cu parola nouă
        </Button>
      </AuthLayout>
    )
  }

  const problem = reset.isError ? problemOf(reset.error) : null
  // Un 400 fără erori pe câmpuri înseamnă link invalid, expirat sau deja folosit.
  if (problem?.status === 400 && Object.keys(problem.fieldErrors).length === 0) {
    return <InvalidLink />
  }

  return (
    <AuthLayout title="Alege o parolă nouă">
      <form onSubmit={form.onSubmit((values) => reset.mutate(values))} noValidate>
        <Stack gap="sm">
          {problem?.message ? (
            <Alert color="red" variant="light" role="alert">
              {problem.message}
            </Alert>
          ) : null}
          <PasswordInput
            label="Parola nouă"
            description={`Cel puțin ${MIN_PASSWORD_LENGTH} caractere.`}
            autoComplete="new-password"
            required
            key={form.key('password')}
            {...form.getInputProps('password')}
          />
          <Button type="submit" loading={reset.isPending} fullWidth mt="xs">
            Salvează parola
          </Button>
        </Stack>
      </form>
    </AuthLayout>
  )
}
