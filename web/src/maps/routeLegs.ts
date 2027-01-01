import type { PlacePoint } from './places'

/** Dus: de la plecare, prin opriri, până la ultima oprire. Întors: de la ultima oprire înapoi acasă. */
export type LegDirection = 'dus' | 'intors'

/** Ce arată harta: tot traseul, doar dusul sau doar întorsul. */
export type RouteView = 'traseul' | 'dus' | 'intors'

/**
 * Culorile porțiunilor, în ordine: niciuna verde, ca să se vadă pe hartă,
 * și destul de diferite între ele ca porțiunile vecine să nu se confunde.
 */
export const LEG_PALETTE = ['#1565c0', '#ef6c00', '#8e24aa', '#d81b60', '#00838f', '#6d4c41', '#3949ab', '#c62828'] as const

/** Culoarea porțiunii cu numărul dat; aceeași pe hartă și în lista porțiunilor. */
export function legColor(index: number): string {
  return LEG_PALETTE[index % LEG_PALETTE.length]
}

export interface RoutePath {
  polyline: string
  direction: LegDirection
  color: string
}

/** Drum dus-întors: sosirea e chiar plecarea. */
export function isRoundTrip(points: PlacePoint[]): boolean {
  const first = points.at(0)
  const last = points.at(-1)
  return points.length > 1 && !!first && !!last && first.lat === last.lat && first.lng === last.lng
}

/** Direcția fiecărei porțiuni: la dus-întors cu opriri, ultima e întorsul; restul sunt dus. */
export function legDirections(legCount: number, roundTrip: boolean): LegDirection[] {
  return Array.from({ length: legCount }, (_, i) => (roundTrip && legCount > 1 && i === legCount - 1 ? 'intors' : 'dus'))
}

/** Comutatorul are rost doar când există și dus, și întors. */
export function hasReturnLeg(legCount: number, roundTrip: boolean): boolean {
  return roundTrip && legCount > 1
}

/**
 * Liniile de desenat pentru vederea aleasă. Dacă lipsește linia vreunei porțiuni,
 * se desenează tot traseul dintr-o bucată, ca înainte.
 */
export function routePaths(
  route: { polyline: string; legs: { polyline: string }[] },
  roundTrip: boolean,
  view: RouteView,
): RoutePath[] {
  if (route.legs.length === 0 || route.legs.some((leg) => !leg.polyline)) {
    return route.polyline ? [{ polyline: route.polyline, direction: 'dus', color: legColor(0) }] : []
  }
  const directions = legDirections(route.legs.length, roundTrip)
  return route.legs
    .map((leg, i) => ({ polyline: leg.polyline, direction: directions[i], color: legColor(i) }))
    .filter((path) => view === 'traseul' || path.direction === view)
}
