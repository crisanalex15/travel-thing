import { Anchor, Box, Container, Paper, Stack, Text, Title } from '@mantine/core'
import type { ReactNode } from 'react'
import { Link } from 'react-router'

/** Cadrul paginilor de cont: fundalul verde deschis și un card centrat, ca în aplicația veche. */
export function AuthLayout({ title, subtitle, children }: { title: string; subtitle?: ReactNode; children: ReactNode }) {
  return (
    <Box mih="100vh" bg="itinerar.0" py={{ base: 'xl', sm: 64 }}>
      <Container size={440}>
        <Stack gap="lg">
          <Anchor component={Link} to="/" underline="never" ta="center">
            <Text component="span" fz={32} fw={700} c="itinerar.8" style={{ letterSpacing: '-0.5px' }}>
              Itinerar
            </Text>
          </Anchor>
          <Paper withBorder shadow="sm" p={{ base: 'lg', sm: 'xl' }} radius="lg">
            <Stack gap="md">
              <Stack gap={4}>
                <Title order={1} fz={24}>
                  {title}
                </Title>
                {subtitle ? (
                  <Text c="dimmed" fz="sm">
                    {subtitle}
                  </Text>
                ) : null}
              </Stack>
              {children}
            </Stack>
          </Paper>
        </Stack>
      </Container>
    </Box>
  )
}
