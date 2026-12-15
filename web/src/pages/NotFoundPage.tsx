import { Button, Text } from '@mantine/core'
import { Link } from 'react-router'
import { AuthLayout } from '../components/AuthLayout'

export function NotFoundPage() {
  return (
    <AuthLayout title="Pagina nu există">
      <Text>Adresa pe care ai deschis-o nu duce la nicio pagină din Itinerar.</Text>
      <Button component={Link} to="/" fullWidth>
        Mergi la pagina de start
      </Button>
    </AuthLayout>
  )
}
