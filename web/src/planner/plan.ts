import type { components } from '../api/schema'
import type { PlacePoint } from '../maps/places'

export type FuelType = components['schemas']['FuelType']
export type CarType = NonNullable<components['schemas']['CarType']>

export const MAX_STOPS = 10
export const MAX_PEOPLE = 9
export const PLAN_STORAGE_KEY = 'itinerar.plan.v1'

export const FUEL_TYPES: readonly FuelType[] = ['benzina', 'motorina', 'gpl', 'benzinaPremium', 'motorinaPremium']
export const CAR_TYPES: readonly CarType[] = ['small', 'compact', 'suv']

/**
 * Planul din formular (design, decizia 9). Opririle pot fi goale cât timp persoana încă le caută;
 * datele sunt „AAAA-LL-ZZ”, ca în `<input type="date">` și în API.
 */
export interface PlanState {
  version: 1
  start: PlacePoint | null
  stops: (PlacePoint | null)[]
  /** „Mă întorc de unde am plecat”: sosirea e plecarea. */
  returnToStart: boolean
  end: PlacePoint | null
  fuelType: FuelType
  /** Fals: „Nu știu” consumul, deci se folosește consumul orientativ după tipul mașinii. */
  knowsConsumption: boolean
  consumption: number | null
  carType: CarType
  priceMode: 'auto' | 'manual'
  manualPrice: number | null
  /** „Împart costul între persoane”: doar atunci contează numărul de persoane și se arată costul pe persoană. */
  splitCost: boolean
  people: number
}

/** Ziua de azi, în ora locală, ca „AAAA-LL-ZZ”. */
export function today(now = new Date()): string {
  const local = new Date(now.getTime() - now.getTimezoneOffset() * 60_000)
  return local.toISOString().slice(0, 10)
}

/**
 * Planul gol: benzină, costul neîmpărțit (2 persoane dacă se împarte). Fără date de plecare și întoarcere:
 * costul nu depinde de ele, iar datele reale le va nota aplicația Android la pornirea călătoriei.
 */
export function emptyPlan(): PlanState {
  return {
    version: 1,
    start: null,
    stops: [],
    returnToStart: true,
    end: null,
    fuelType: 'benzina',
    knowsConsumption: true,
    consumption: null,
    carType: 'compact',
    priceMode: 'auto',
    manualPrice: null,
    splitCost: false,
    people: 2,
  }
}

/** Punctele traseului, în ordine; null dacă lipsește vreunul. */
export function routePoints(plan: PlanState): PlacePoint[] | null {
  const end = plan.returnToStart ? plan.start : plan.end
  if (!plan.start || !end || plan.stops.some((s) => s === null)) {
    return null
  }
  return [plan.start, ...(plan.stops as PlacePoint[]), end]
}

/** Punctele alese până acum, pentru hartă (fără golurile încă necăutate). */
export function chosenPoints(plan: PlanState): PlacePoint[] {
  const end = plan.returnToStart ? plan.start : plan.end
  return [plan.start, ...plan.stops, end].filter((p): p is PlacePoint => p !== null)
}

type Fields = Omit<PlanState, 'version' | 'start' | 'stops' | 'end' | 'returnToStart'>

export type PlanAction =
  | { type: 'setStart'; point: PlacePoint | null }
  | { type: 'setEnd'; point: PlacePoint | null }
  | { type: 'setReturnToStart'; value: boolean }
  | { type: 'addStop' }
  | { type: 'setStop'; index: number; point: PlacePoint | null }
  | { type: 'moveStop'; index: number; offset: -1 | 1 }
  | { type: 'removeStop'; index: number }
  | { [K in keyof Fields]: { type: 'set'; field: K; value: Fields[K] } }[keyof Fields]
  | { type: 'reset' }

export function planReducer(plan: PlanState, action: PlanAction): PlanState {
  switch (action.type) {
    case 'setStart':
      return { ...plan, start: action.point }
    case 'setEnd':
      return { ...plan, end: action.point }
    case 'setReturnToStart':
      return { ...plan, returnToStart: action.value }
    case 'addStop':
      return plan.stops.length >= MAX_STOPS ? plan : { ...plan, stops: [...plan.stops, null] }
    case 'setStop':
      return { ...plan, stops: plan.stops.map((s, i) => (i === action.index ? action.point : s)) }
    case 'moveStop': {
      const target = action.index + action.offset
      if (target < 0 || target >= plan.stops.length) {
        return plan
      }
      const stops = [...plan.stops]
      ;[stops[action.index], stops[target]] = [stops[target], stops[action.index]]
      return { ...plan, stops }
    }
    case 'removeStop':
      return { ...plan, stops: plan.stops.filter((_, i) => i !== action.index) }
    case 'set':
      return { ...plan, [action.field]: action.value }
    case 'reset':
      return emptyPlan()
  }
}

// --- Păstrarea în localStorage: doar planul, fără nimic din cont. ---

const isObject = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null
const isFiniteNumber = (v: unknown): v is number => typeof v === 'number' && Number.isFinite(v)

function isPoint(v: unknown): v is PlacePoint {
  return (
    isObject(v) &&
    typeof v.name === 'string' &&
    v.name.length > 0 &&
    isFiniteNumber(v.lat) &&
    isFiniteNumber(v.lng) &&
    Math.abs(v.lat) <= 90 &&
    Math.abs(v.lng) <= 180 &&
    (v.placeId === undefined || typeof v.placeId === 'string')
  )
}

const pointOrNull = (v: unknown) => v === null || isPoint(v)
const numberOrNull = (v: unknown) => v === null || isFiniteNumber(v)

/** Verifică un plan citit din browser; orice valoare neașteptată îl face invalid. */
export function isValidPlan(v: unknown): v is PlanState {
  return (
    isObject(v) &&
    v.version === 1 &&
    pointOrNull(v.start) &&
    Array.isArray(v.stops) &&
    v.stops.length <= MAX_STOPS &&
    v.stops.every(pointOrNull) &&
    typeof v.returnToStart === 'boolean' &&
    pointOrNull(v.end) &&
    FUEL_TYPES.includes(v.fuelType as FuelType) &&
    typeof v.knowsConsumption === 'boolean' &&
    numberOrNull(v.consumption) &&
    CAR_TYPES.includes(v.carType as CarType) &&
    (v.priceMode === 'auto' || v.priceMode === 'manual') &&
    numberOrNull(v.manualPrice) &&
    typeof v.splitCost === 'boolean' &&
    Number.isInteger(v.people) &&
    (v.people as number) >= 1 &&
    (v.people as number) <= MAX_PEOPLE
  )
}

/** Planul salvat sau, dacă lipsește ori e invalid, unul gol. */
export function loadPlan(storage: Storage = localStorage): PlanState {
  try {
    const raw = storage.getItem(PLAN_STORAGE_KEY)
    if (raw) {
      const stored: unknown = JSON.parse(raw)
      // Planurile salvate înainte de „Împart costul” nu au câmpul: implicit, costul nu se împarte.
      const parsed: unknown = isObject(stored) ? { splitCost: false, ...stored } : stored
      if (isValidPlan(parsed)) {
        // Câmpurile scoase din plan (rovinieta și datele drumului) nu se mai păstrează dintr-un plan vechi.
        const {
          hasValidVignette: _vignette,
          emissionClass: _emission,
          departureDate: _departure,
          returnDate: _return,
          ...plan
        } = parsed as PlanState & Record<string, unknown>
        return plan
      }
    }
  } catch {
    // JSON stricat sau stocare indisponibilă: se pornește de la un plan gol.
  }
  return emptyPlan()
}

export function savePlan(plan: PlanState, storage: Storage = localStorage): void {
  try {
    storage.setItem(PLAN_STORAGE_KEY, JSON.stringify(plan))
  } catch {
    // Stocare plină sau dezactivată: planul merge în continuare, doar nu se păstrează.
  }
}
