import { ActionIcon, Autocomplete, Loader, Tooltip } from '@mantine/core'
import { useDebouncedValue } from '@mantine/hooks'
import { IconMapPin } from '@tabler/icons-react'
import { useEffect, useState, type ReactNode } from 'react'
import { mapsApiKey } from '../maps/config'
import { MapPickerModal } from '../maps/MapPickerModal'
import { usePlaceSearch, type PlacePoint, type PlaceSuggestion } from '../maps/places'

interface PlaceInputProps {
  label: string
  value: PlacePoint | null
  onChange: (point: PlacePoint | null) => void
  error?: string
  placeholder?: string
  /** Eticheta doar pentru cititoarele de ecran, când rândul are deja alt reper (linia traseului). */
  hideLabel?: boolean
}

/**
 * Un punct al traseului, ales prin căutarea Google (spec „Alegerea punctelor traseului”).
 * Textul scris fără o alegere din listă nu e un punct: câmpul rămâne gol până la alegere.
 */
export function PlaceInput({ label, value, onChange, error, placeholder, hideLabel = false }: PlaceInputProps) {
  const search = usePlaceSearch()
  const [picking, setPicking] = useState(false)
  // Pinul pe hartă cere harta, deci cheia; căutarea poate lipsi (de exemplu Places API neactivat).
  const canPick = mapsApiKey() !== null
  const [text, setText] = useState(value?.name ?? '')
  const [debounced] = useDebouncedValue(text, 250)
  // Când punctul se schimbă din afară (plan nou, mutarea opririlor), textul îl urmează.
  const [shown, setShown] = useState(value)
  if (value !== shown) {
    setShown(value)
    setText(value?.name ?? '')
  }

  // Se caută doar textul scris de persoană, nu numele punctului deja ales.
  const query = search && debounced.trim().length >= 2 && debounced !== (value?.name ?? '') ? debounced : null
  const [found, setFound] = useState<{ query: string; items: PlaceSuggestion[]; failed?: string } | null>(null)

  useEffect(() => {
    if (!search || !query) return
    let active = true
    search
      .suggest(query)
      .then((items) => active && setFound({ query, items }))
      .catch((error: unknown) => {
        // Fără asta, o cheie fără Places API (New) ar arăta doar „nicio sugestie”.
        console.error('Căutarea Google a eșuat', error)
        if (active) setFound({ query, items: [], failed: error instanceof Error ? error.message : String(error) })
      })
    return () => {
      active = false
    }
  }, [search, query])

  const suggestions = query && found?.query === query ? found.items : []
  // Sugestiile vin după ce persoana a scris; lista se deschide când sosesc, cât timp câmpul are focus.
  const [focused, setFocused] = useState(false)
  const loading = query !== null && found?.query !== query
  const searchFailed = query && found?.query === query ? found.failed : undefined

  const choose = async (chosenText: string) => {
    const suggestion = suggestions.find((s) => s.text === chosenText)
    if (!search || !suggestion) return
    try {
      const point = await search.resolve(suggestion)
      setShown(point)
      setText(point.name)
      onChange(point)
    } catch {
      setText('')
      onChange(null)
    }
  }

  const pickButton: ReactNode = canPick ? (
    <Tooltip label="Alege pe hartă">
      <ActionIcon variant="subtle" aria-label={`Alege ${label.toLowerCase()} pe hartă`} onClick={() => setPicking(true)}>
        <IconMapPin size={18} stroke={1.8} />
      </ActionIcon>
    </Tooltip>
  ) : null

  return (
    <>
      <Autocomplete
        label={hideLabel ? undefined : label}
        aria-label={hideLabel ? label : undefined}
        placeholder={
          search ? (placeholder ?? 'Caută un oraș sau un loc') : canPick ? 'Alege pe hartă, cu pinul' : 'Căutarea are nevoie de cheia Google Maps'
        }
        readOnly={!search}
        value={text}
        onChange={(next) => {
          setText(next)
          if (value && next !== value.name) {
            onChange(null)
          }
        }}
        onOptionSubmit={(chosen) => void choose(chosen)}
        data={suggestions.map((s) => s.text)}
        // Google a filtrat deja; filtrul Mantine ar ascunde potriviri fără diacritice.
        filter={({ options }) => options}
        error={error ?? (searchFailed ? `Căutarea Google nu merge: ${searchFailed}` : undefined)}
        rightSection={loading ? <Loader size="xs" /> : pickButton}
        rightSectionPointerEvents="all"
        dropdownOpened={focused && suggestions.length > 0}
        onFocus={() => setFocused(true)}
        onBlur={() => setFocused(false)}
        comboboxProps={{ withinPortal: true }}
      />
      {canPick ? (
        <MapPickerModal
          opened={picking}
          title={label}
          initial={value}
          onClose={() => setPicking(false)}
          onConfirm={(point) => {
            setPicking(false)
            setShown(point)
            setText(point.name)
            onChange(point)
          }}
        />
      ) : null}
    </>
  )
}
