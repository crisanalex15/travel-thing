import { Alert, Anchor, Button, PasswordInput, Stack, Text, TextInput } from '@mantine/core'
import { useForm } from '@mantine/form'
import { useMutation } from '@tanstack/react-query'
import { Link } from 'react-router'
import { api } from '../api/client'
import { expectOk, problemOf } from '../api/problems'
import { AuthLayout } from '../components/AuthLayout'
import { ProblemAlert } from '../components/ProblemAlert'
import { MIN_PASSWORD_LENGTH, validateEmail, validatePassword, validateRequired } from './validation'

const FIELDS = ['email', 'displayName', 'password'] as const

export function RegisterPage() {
  const form = useForm({
    mode: 'uncontrolled',
    initialValues: { email: '', displayName: '', password: '' },
    validate: {
      email: validateEmail,
      displayName: validateRequired('Numele afișat este obligatoriu.'),
      password: validatePassword,
    },
  })

  const register = useMutation({
    mutationFn: (values: typeof form.values) =>
      expectOk(api.POST('/auth/register', { body: { ...values, email: values.email.trim() } }), FIELDS),
    onError: (error) => form.setErrors(problemOf(error).fieldErrors),
  })

  if (register.isSuccess) {
    return (
      <AuthLayout title="Verifică-ți emailul">
        <Alert color="itinerar" variant="light">
          Ți-am trimis un email de confirmare la <strong>{register.variables.email.trim()}</strong>. Deschide linkul din el
          ca să-ți activezi contul.
        </Alert>
        <Text fz="sm">
          N-a ajuns?{' '}
          <Anchor component={Link} to="/retrimite-confirmarea">
            Retrimite emailul de confirmare
          </Anchor>
        </Text>
        <Anchor component={Link} to="/autentificare" fz="sm">
          Înapoi la autentificare
        </Anchor>
      </AuthLayout>
    )
  }

  const problem = register.isError ? problemOf(register.error) : null

  return (
    <AuthLayout title="Creează un cont" subtitle="Planifică drumuri, vezi costul și păstrează istoricul cheltuielilor.">
      <form onSubmit={form.onSubmit((values) => register.mutate(values))} noValidate>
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
          <TextInput
            label="Nume afișat"
            autoComplete="name"
            required
            key={form.key('displayName')}
            {...form.getInputProps('displayName')}
          />
          <PasswordInput
            label="Parolă"
            description={`Cel puțin ${MIN_PASSWORD_LENGTH} caractere.`}
            autoComplete="new-password"
            required
            key={form.key('password')}
            {...form.getInputProps('password')}
          />
          <Button type="submit" loading={register.isPending} fullWidth mt="xs">
            Creează contul
          </Button>
        </Stack>
      </form>
      <Text fz="sm" ta="center">
        Ai deja cont?{' '}
        <Anchor component={Link} to="/autentificare">
          Autentifică-te
        </Anchor>
      </Text>
    </AuthLayout>
  )
}
