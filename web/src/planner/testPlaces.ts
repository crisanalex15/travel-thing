import type { PlacePoint, PlaceSearch } from '../maps/places'

/** Locurile pe care le „găsește” căutarea falsă din teste. */
export const PLACES: Record<string, PlacePoint> = {
  Arad: { name: 'Arad', lat: 46.1866, lng: 21.3123, placeId: 'arad' },
  Deva: { name: 'Deva', lat: 45.8667, lng: 22.9, placeId: 'deva' },
  Sibiu: { name: 'Sibiu', lat: 45.7983, lng: 24.1256, placeId: 'sibiu' },
  'Cluj-Napoca': { name: 'Cluj-Napoca', lat: 46.7712, lng: 23.6236, placeId: 'cluj' },
}

/** Căutarea falsă: potrivire după începutul numelui, ca „Arad, România”. */
export function fakePlaceSearch(): PlaceSearch {
  return {
    suggest: async (input) =>
      Object.values(PLACES)
        .filter((p) => p.name.toLowerCase().startsWith(input.trim().toLowerCase()))
        .map((p) => ({ placeId: p.placeId!, text: `${p.name}, România`, mainText: p.name })),
    resolve: async (s) => Object.values(PLACES).find((p) => p.placeId === s.placeId)!,
    describe: async (lat, lng) =>
      Object.values(PLACES).find((p) => Math.abs(p.lat - lat) < 0.05 && Math.abs(p.lng - lng) < 0.05)?.name ?? null,
  }
}
