import { Alert, Box, Button, Container, Group, Loader, Paper, Stack, Text, Title } from '@mantine/core'
import { notifications } from '@mantine/notifications'
import { useMutation } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { api } from '../api/client'
import { useMe } from '../api/me'
import { expectOk, problemOf } from '../api/problems'
import { endSession } from '../auth/session'

export function HomePage() {
  const navigate = useNavigate()
  const me = useMe()

  const leave = () => {
    navigate('/autentificare', { replace: true })
    endSession()
  }

  const logout = useMutation({
    // Și dacă serverul nu răspunde, persoana iese din aplicație; cookie-ul expiră singur.
    mutationFn: () => api.POST('/auth/logout').catch(() => undefined),
    onSettled: leave,
  })

  const logoutAll = useMutation({
    mutationFn: () => expectOk(api.POST('/auth/logout-all')),
    onSuccess: leave,
    onError: (error) =>
      notifications.show({ color: 'red', title: 'Deconectarea n-a reușit', message: problemOf(error).message }),
  })

  return (
    <Box mih="100vh" bg="itinerar.0">
      <Box component="header" bg="itinerar.7" c="white" py="sm">
        <Container size="md">
          <Group justify="space-between">
            <Text fz={22} fw={700}>
              Itinerar
            </Text>
            <Button variant="white" color="itinerar.8" size="xs" onClick={() => logout.mutate()} loading={logout.isPending}>
              Deconectare
            </Button>
          </Group>
        </Container>
      </Box>

      <Container size="md" py="xl">
        <Paper withBorder shadow="sm" p="xl" radius="lg">
          {me.isPending ? (
            <Loader aria-label="Se încarcă contul" />
          ) : me.isError ? (
            <Alert color="red" variant="light" role="alert">
              {problemOf(me.error).message ?? 'Contul nu s-a putut încărca.'}
            </Alert>
          ) : me.data ? (
            <Stack gap="md">
              <Stack gap={4}>
                <Title order={1} fz={26}>
                  Bună, {me.data.displayName}!
                </Title>
                <Text c="dimmed">{me.data.email}</Text>
              </Stack>
              <Text>Planificarea călătoriilor vine în curând: traseu, cost estimat și istoricul cheltuielilor.</Text>
              <Group>
                <Button variant="default" onClick={() => logoutAll.mutate()} loading={logoutAll.isPending}>
                  Deconectare de pe toate dispozitivele
                </Button>
              </Group>
            </Stack>
          ) : null}
        </Paper>
      </Container>
    </Box>
  )
}
