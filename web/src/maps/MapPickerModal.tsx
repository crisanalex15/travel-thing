import { Button, Group, Modal, Stack, Text } from '@mantine/core'
import { AdvancedMarker, Map, Pin, type MapMouseEvent } from '@vis.gl/react-google-maps'
import { useState } from 'react'
import { mapsMapId } from './config'
import { pointAt, usePlaceSearch, type PlacePoint } from './places'

const ROMANIA = { lat: 45.9432, lng: 24.9668 }
const coordinate = new Intl.NumberFormat('ro-RO', { minimumFractionDigits: 6, maximumFractionDigits: 6 })

interface MapPickerModalProps {
  opened: boolean
  title: string
  /** Punctul ales deja, ca harta să pornească de acolo. */
  initial: PlacePoint | null
  onClose: () => void
  onConfirm: (point: PlacePoint) => void
}

/**
 * Alegerea unui punct cu un pin pe hartă, ca în Travel-Thing (LocationPickerModal): click pe hartă,
 * apoi „Confirmă locația”. Numele vine din geocodarea inversă, dacă există.
 */
export function MapPickerModal({ opened, title, initial, onClose, onConfirm }: MapPickerModalProps) {
  const search = usePlaceSearch()
  const [selected, setSelected] = useState<google.maps.LatLngLiteral | null>(null)
  const [busy, setBusy] = useState(false)

  const close = () => {
    setSelected(null)
    onClose()
  }

  const confirm = async () => {
    if (!selected) return
    setBusy(true)
    try {
      onConfirm(await pointAt(search, selected.lat, selected.lng))
      setSelected(null)
    } finally {
      setBusy(false)
    }
  }

  const pin = selected ?? (initial ? { lat: initial.lat, lng: initial.lng } : null)

  return (
    <Modal opened={opened} onClose={close} title={title} size="xl" centered>
      <Stack gap="sm">
        <Text fz="sm" c="dimmed">
          Dă click pe hartă ca să pui pinul.
        </Text>
        <div style={{ height: 420, borderRadius: 8, overflow: 'hidden' }}>
          {opened ? (
            <Map
              mapId={mapsMapId()}
              defaultCenter={initial ?? ROMANIA}
              defaultZoom={initial ? 12 : 7}
              gestureHandling="greedy"
              clickableIcons={false}
              style={{ width: '100%', height: '100%' }}
              onClick={(event: MapMouseEvent) => {
                const latLng = event.detail.latLng
                if (latLng) setSelected(latLng)
              }}
            >
              {pin ? (
                <AdvancedMarker position={pin}>
                  <Pin background="#4caf50" borderColor="#2e7d32" glyphColor="white" />
                </AdvancedMarker>
              ) : null}
            </Map>
          ) : null}
        </div>
        {selected ? (
          <Text fz="sm">
            Latitudine {coordinate.format(selected.lat)}, longitudine {coordinate.format(selected.lng)}
          </Text>
        ) : null}
        <Group justify="flex-end">
          <Button variant="default" onClick={close}>
            Anulează
          </Button>
          <Button onClick={() => void confirm()} disabled={!selected} loading={busy}>
            Confirmă locația
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}
