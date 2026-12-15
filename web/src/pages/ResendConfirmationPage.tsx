import { Alert, Anchor, Button, Stack, TextInput } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useMutation } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import { api } from '../api/client'
import { expectOk, problemOf } from '../api/problems'
import { AuthLayout } from '../components/AuthLayout'
import { ProblemAlert } from '../components/ProblemAlert'
import { validateEmail } from './validation'

export function ResendConfirmationPage() {
  const [params] = useSearchParams()
  const form = useForm({
    mode: 'uncontrolled',
    initialValues: { email: params.get('email') ?? '' },
    validate: { email: validateEmail },
  })

  const resend = useMutation({
    mutationFn: ({ email }: { email: string }) =>
      expectOk(api.POST('/auth/resend-confirmation', { body: { email: email.trim() } }), ['email']),
    onError: (error) => form.setErrors(problemOf(error).fieldErrors),
  })

  if (resend.isSuccess) {
    return (
      <AuthLayout title="Verifică-ți emailul">
        <Alert color="itinerar" variant="light">
          Dacă există un cont neconfirmat pe adresa <strong>{resend.variables.email.trim()}</strong>, ți-am trimis un
          email nou de confirmare.
        </Alert>
        <Anchor component={Link} to="/autentificare" fz="sm">
          Înapoi la autentificare
        </Anchor>
      </AuthLayout>
    )
  }

  const problem = resend.isError ? problemOf(resend.error) : null

  return (
    <AuthLayout title="Retrimite confirmarea" subtitle="Îți trimitem din nou linkul de confirmare a contului.">
      <form onSubmit={form.onSubmit((values) => resend.mutate(values))} noValidate>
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
          <Button type="submit" loading={resend.isPending} fullWidth mt="xs">
            Retrimite emailul
          </Button>
        </Stack>
      </form>
      <Anchor component={Link} to="/autentificare" fz="sm" ta="center">
        Înapoi la autentificare
      </Anchor>
    </AuthLayout>
  )
}
