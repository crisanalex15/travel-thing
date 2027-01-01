import { Anchor, Box, Button, Container, Group, Text } from '@mantine/core'
import { Link } from 'react-router'
import { useSessionStatus } from '../auth/useSessionStatus'

/** Semnul Itinerar: două puncte legate de un drum, ca pe hartă. */
function BrandMark() {
  return (
    <svg width="26" height="26" viewBox="0 0 26 26" aria-hidden="true">
      <path d="M6 20 C 6 11, 20 15, 20 6" fill="none" stroke="#4caf50" strokeWidth="2.5" strokeLinecap="round" />
      <circle cx="6" cy="20" r="3.5" fill="#2e7d32" />
      <circle cx="20" cy="6" r="3.5" fill="white" stroke="#2e7d32" strokeWidth="2.5" />
    </svg>
  )
}

/**
 * Antetul comun (design, decizia 9): „Itinerar” și, în dreapta, autentificarea sau contul.
 * `fluid`: pe toată lățimea, pentru pagina cu harta.
 */
export function AppHeader({ fluid = false }: { fluid?: boolean }) {
  const status = useSessionStatus()

  return (
    <Box component="header" bg="white" py={10} style={{ borderBottom: '1px solid #e2e8e3', position: 'relative', zIndex: 3 }}>
      <Container size="xl" fluid={fluid} px={fluid ? 'md' : undefined}>
        <Group justify="space-between">
          <Anchor component={Link} to="/" underline="never">
            <Group gap={8} wrap="nowrap">
              <BrandMark />
              <Text component="span" fz={22} fw={800} c="itinerar.8" style={{ letterSpacing: '-0.02em' }}>
                Itinerar
              </Text>
            </Group>
          </Anchor>
          {status === 'authenticated' ? (
            <Button component={Link} to="/cont" variant="light" size="xs">
              Contul meu
            </Button>
          ) : status === 'anonymous' ? (
            <Button component={Link} to="/autentificare" variant="filled" size="xs">
              Autentificare
            </Button>
          ) : null}
        </Group>
      </Container>
    </Box>
  )
}
