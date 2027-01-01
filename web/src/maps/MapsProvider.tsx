import { APIProvider, useMapsLibrary } from '@vis.gl/react-google-maps'
import { useMemo, type ReactNode } from 'react'
import { mapsApiKey } from './config'
import { createGooglePlaceSearch, PlaceSearchContext } from './places'

function GooglePlaceSearch({ children }: { children: ReactNode }) {
  const places = useMapsLibrary('places')
  const geocoding = useMapsLibrary('geocoding')
  const search = useMemo(() => (places ? createGooglePlaceSearch(places, geocoding) : null), [places, geocoding])
  return <PlaceSearchContext value={search}>{children}</PlaceSearchContext>
}

/** Încarcă Maps JavaScript API (cu `places` și `geometry`) când există cheia; altfel nu încarcă nimic. */
export function MapsProvider({ children }: { children: ReactNode }) {
  const apiKey = mapsApiKey()
  if (!apiKey) {
    return children
  }
  return (
    <APIProvider apiKey={apiKey} libraries={['places', 'geometry', 'marker']} language="ro" region="RO">
      <GooglePlaceSearch>{children}</GooglePlaceSearch>
    </APIProvider>
  )
}
