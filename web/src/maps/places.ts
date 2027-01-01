import { createContext, useContext } from 'react'

/** Un loc ales, cu numele afișat și coordonatele. */
export interface PlacePoint {
  name: string
  lat: number
  lng: number
  placeId?: string
}

export interface PlaceSuggestion {
  placeId: string
  /** Textul complet, de exemplu „Arad, România”. */
  text: string
  /** Partea principală, de exemplu „Arad”. */
  mainText: string
}

/**
 * Căutarea locurilor (design, decizia 8). În aplicație vine din Places API (New), restrânsă la România;
 * în teste se înlocuiește cu una falsă prin `PlaceSearchContext`.
 */
export interface PlaceSearch {
  suggest(input: string): Promise<PlaceSuggestion[]>
  /** Detaliile locului ales; încheie sesiunea de căutare (Google taxează o sesiune, nu fiecare literă). */
  resolve(suggestion: PlaceSuggestion): Promise<PlacePoint>
  /** Numele locului de la niște coordonate (pinul pus pe hartă); null dacă Google nu știe. */
  describe(lat: number, lng: number): Promise<string | null>
}

const coordinates = new Intl.NumberFormat('ro-RO', { minimumFractionDigits: 4, maximumFractionDigits: 4 })

/** Punctul ales pe hartă, cu numele dat de Google sau, altfel, cu coordonatele lui. */
export async function pointAt(search: PlaceSearch | null, lat: number, lng: number): Promise<PlacePoint> {
  let name: string | null = null
  try {
    name = (await search?.describe(lat, lng)) ?? null
  } catch {
    // Fără geocodare (API neactivat, fără rețea): punctul rămâne cu coordonatele.
  }
  return { name: name ?? `Punct pe hartă (${coordinates.format(lat)}; ${coordinates.format(lng)})`, lat, lng }
}

export const PlaceSearchContext = createContext<PlaceSearch | null>(null)

/** Căutarea disponibilă sau null, cât timp biblioteca Google nu e încărcată (sau lipsește cheia). */
export function usePlaceSearch(): PlaceSearch | null {
  return useContext(PlaceSearchContext)
}

/** Partea cea mai scurtă și utilă a unei adrese: localitatea, altfel prima componentă. */
function shortName(result: google.maps.GeocoderResult): string {
  const pick = (type: string) => result.address_components.find((c) => c.types.includes(type))?.long_name
  return pick('locality') ?? pick('administrative_area_level_2') ?? pick('route') ?? result.formatted_address
}

/** Căutarea peste bibliotecile `places` și `geocoding` din Maps JavaScript API. */
export function createGooglePlaceSearch(
  places: google.maps.PlacesLibrary,
  geocoding: google.maps.GeocodingLibrary | null = null,
): PlaceSearch {
  let session: google.maps.places.AutocompleteSessionToken | null = null
  const predictions = new Map<string, google.maps.places.PlacePrediction>()

  return {
    async suggest(input) {
      const text = input.trim()
      if (text.length < 2) {
        return []
      }
      session ??= new places.AutocompleteSessionToken()
      const { suggestions } = await places.AutocompleteSuggestion.fetchAutocompleteSuggestions({
        input: text,
        sessionToken: session,
        includedRegionCodes: ['ro'],
        language: 'ro',
      })
      const result: PlaceSuggestion[] = []
      for (const { placePrediction } of suggestions) {
        if (!placePrediction) {
          continue
        }
        predictions.set(placePrediction.placeId, placePrediction)
        result.push({
          placeId: placePrediction.placeId,
          text: placePrediction.text.text,
          mainText: placePrediction.mainText?.text ?? placePrediction.text.text,
        })
      }
      return result
    },

    async resolve(suggestion) {
      const prediction = predictions.get(suggestion.placeId)
      const place = prediction ? prediction.toPlace() : new places.Place({ id: suggestion.placeId })
      await place.fetchFields({ fields: ['displayName', 'location'] })
      session = null
      predictions.clear()
      const location = place.location
      if (!location) {
        throw new Error('Locul ales nu are coordonate.')
      }
      return {
        name: suggestion.mainText || place.displayName || suggestion.text,
        lat: location.lat(),
        lng: location.lng(),
        placeId: suggestion.placeId,
      }
    },

    async describe(lat, lng) {
      if (!geocoding) return null
      const { results } = await new geocoding.Geocoder().geocode({ location: { lat, lng }, language: 'ro' })
      return results[0] ? shortName(results[0]) : null
    },
  }
}
