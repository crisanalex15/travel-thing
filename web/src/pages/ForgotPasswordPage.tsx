import { Alert, Anchor, Button, Stack, TextInput } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useMutation } from '@tanstack/react-query'
import { Link } from 'react-router'
import { api } from '../api/client'
import { expectOk, problemOf } from '../api/problems'
import { AuthLayout } from '../components/AuthLayout'
import { ProblemAlert } from '../components/ProblemAlert'
import { validateEmail } from './validation'

export function ForgotPasswordPage() {
  const form = useForm({
    mode: 'uncontrolled',
    initialValues: { email: '' },
    validate: { email: validateEmail },
  })

  const request = useMutation({
    mutationFn: ({ email }: { email: string }) =>
      expectOk(api.POST('/auth/forgot-password', { body: { email: email.trim() } }), ['email']),
    onError: (error) => form.setErrors(problemOf(error).fieldErrors),
  })

  if (request.isSuccess) {
    return (
      <AuthLayout title="Verifică-ți emailul">
        <Alert color="itinerar" variant="light">
          Dacă adresa <strong>{request.variables.email.trim()}</strong> are cont, ți-am trimis un link de resetare a
          parolei. Linkul e valabil o oră.
        </Alert>
        <Anchor component={Link} to="/autentificare" fz="sm">
          Înapoi la autentificare
        </Anchor>
      </AuthLayout>
    )
  }

  const problem = request.isError ? problemOf(request.error) : null

  return (
    <AuthLayout title="Ai uitat parola?" subtitle="Îți trimitem pe email un link cu care alegi o parolă nouă.">
      <form onSubmit={form.onSubmit((values) => request.mutate(values))} noValidate>
        <Stack gap="sm">
          <ProblemAlert message={problem?.message} />
          <TextInput
            label="Email"
            type="email"
            autoComplete="email"
            required
            key={form.key('email')}
            {...form.getInputProps('email')}
          />
          <Button type="submit" loading={request.isPending} fullWidth mt="xs">
            Trimite linkul
          </Button>
        </Stack>
      </form>
      <Anchor component={Link} to="/autentificare" fz="sm" ta="center">
        Înapoi la autentificare
      </Anchor>
    </AuthLayout>
  )
}
