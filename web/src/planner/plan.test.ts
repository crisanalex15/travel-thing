import { beforeEach, describe, expect, it } from 'vitest'
import type { PlacePoint } from '../maps/places'
import {
  emptyPlan,
  loadPlan,
  MAX_STOPS,
  PLAN_STORAGE_KEY,
  planReducer,
  routePoints,
  savePlan,
  type PlanState,
} from './plan'

const arad: PlacePoint = { name: 'Arad', lat: 46.1866, lng: 21.3123, placeId: 'arad' }
const deva: PlacePoint = { name: 'Deva', lat: 45.8667, lng: 22.9 }
const sibiu: PlacePoint = { name: 'Sibiu', lat: 45.7983, lng: 24.1256 }
const cluj: PlacePoint = { name: 'Cluj-Napoca', lat: 46.7712, lng: 23.6236 }

function withStops(...stops: PlacePoint[]): PlanState {
  let plan = planReducer(emptyPlan(), { type: 'setStart', point: arad })
  for (const stop of stops) {
    plan = planReducer(plan, { type: 'addStop' })
    plan = planReducer(plan, { type: 'setStop', index: plan.stops.length - 1, point: stop })
  }
  return plan
}

describe('planul gol', () => {
  it('benzină, 2 persoane, costul neîmpărțit, fără date de plecare și întoarcere', () => {
    const plan = emptyPlan()

    expect(plan).not.toHaveProperty('departureDate')
    expect(plan).not.toHaveProperty('returnDate')
    expect(plan.people).toBe(2)
    expect(plan.splitCost).toBe(false)
    expect(plan.fuelType).toBe('benzina')
    expect(plan.returnToStart).toBe(true)
    expect(plan.priceMode).toBe('auto')
  })
})

describe('planReducer', () => {
  it('sosirea implicită e plecarea: Arad → Deva → Sibiu → Arad', () => {
    const plan = withStops(deva, sibiu)

    expect(routePoints(plan)?.map((p) => p.name)).toEqual(['Arad', 'Deva', 'Sibiu', 'Arad'])
  })

  it('cu altă sosire, traseul se termină acolo', () => {
    let plan = withStops(deva)
    plan = planReducer(plan, { type: 'setReturnToStart', value: false })
    expect(routePoints(plan)).toBeNull()

    plan = planReducer(plan, { type: 'setEnd', point: cluj })
    expect(routePoints(plan)?.map((p) => p.name)).toEqual(['Arad', 'Deva', 'Cluj-Napoca'])
  })

  it('o oprire încă necăutată face traseul incomplet', () => {
    const plan = planReducer(withStops(deva), { type: 'addStop' })

    expect(plan.stops).toEqual([deva, null])
    expect(routePoints(plan)).toBeNull()
  })

  it('mută o oprire mai sus și mai jos', () => {
    let plan = withStops(deva, sibiu, cluj)

    plan = planReducer(plan, { type: 'moveStop', index: 2, offset: -1 })
    expect(plan.stops.map((s) => s?.name)).toEqual(['Deva', 'Cluj-Napoca', 'Sibiu'])

    plan = planReducer(plan, { type: 'moveStop', index: 0, offset: 1 })
    expect(plan.stops.map((s) => s?.name)).toEqual(['Cluj-Napoca', 'Deva', 'Sibiu'])
  })

  it('mutarea în afara listei nu schimbă nimic', () => {
    const plan = withStops(deva, sibiu)

    expect(planReducer(plan, { type: 'moveStop', index: 0, offset: -1 })).toBe(plan)
    expect(planReducer(plan, { type: 'moveStop', index: 1, offset: 1 })).toBe(plan)
  })

  it('șterge o oprire', () => {
    const plan = planReducer(withStops(deva, sibiu, cluj), { type: 'removeStop', index: 1 })

    expect(plan.stops.map((s) => s?.name)).toEqual(['Deva', 'Cluj-Napoca'])
  })

  it('cel mult 10 opriri', () => {
    let plan = emptyPlan()
    for (let i = 0; i < MAX_STOPS + 3; i++) {
      plan = planReducer(plan, { type: 'addStop' })
    }

    expect(plan.stops).toHaveLength(MAX_STOPS)
  })

  it('schimbă câmpurile mașinii și ale drumului', () => {
    let plan = planReducer(emptyPlan(), { type: 'set', field: 'knowsConsumption', value: false })
    plan = planReducer(plan, { type: 'set', field: 'carType', value: 'suv' })
    plan = planReducer(plan, { type: 'set', field: 'people', value: 4 })

    expect(plan).toMatchObject({ knowsConsumption: false, carType: 'suv', people: 4 })
  })

  it('„Plan nou” golește tot', () => {
    const plan = planReducer(withStops(deva, sibiu), { type: 'reset' })

    expect(plan).toEqual(emptyPlan())
  })
})

describe('păstrarea planului', () => {
  beforeEach(() => localStorage.clear())

  it('restaurare: planul salvat revine la fel', () => {
    const plan = { ...withStops(deva, sibiu), consumption: 6.5, manualPrice: 8, priceMode: 'manual' as const }

    savePlan(plan)

    expect(loadPlan(localStorage)).toEqual(plan)
  })

  it('fără plan salvat: unul gol', () => {
    expect(loadPlan(localStorage)).toEqual(emptyPlan())
  })

  it.each([
    ['JSON stricat', '{'],
    ['altă versiune', JSON.stringify({ ...emptyPlan(), version: 2 })],
    ['carburant necunoscut', JSON.stringify({ ...emptyPlan(), fuelType: 'kerosen' })],
    ['punct fără coordonate', JSON.stringify({ ...emptyPlan(), start: { name: 'Arad' } })],
    ['prea multe opriri', JSON.stringify({ ...emptyPlan(), stops: Array(11).fill(null) })],
    ['persoane în afara limitelor', JSON.stringify({ ...emptyPlan(), people: 12 })],
  ])('plan invalid (%s): se ignoră', (_, raw) => {
    localStorage.setItem(PLAN_STORAGE_KEY, raw)

    expect(loadPlan(localStorage)).toEqual(emptyPlan())
  })

  it('un plan salvat înainte de „Împart costul” se păstrează, cu costul neîmpărțit', () => {
    const { splitCost: _, ...old } = { ...withStops(deva), people: 4 }
    localStorage.setItem(PLAN_STORAGE_KEY, JSON.stringify(old))

    expect(loadPlan(localStorage)).toEqual({ ...withStops(deva), people: 4, splitCost: false })
  })

  it('un plan salvat cu rovinietă și date se păstrează, fără câmpurile acestea', () => {
    localStorage.setItem(
      PLAN_STORAGE_KEY,
      JSON.stringify({ ...withStops(deva), hasValidVignette: false, emissionClass: 'euroVI', departureDate: '2026-12-17', returnDate: 'mâine' }),
    )

    expect(loadPlan(localStorage)).toEqual(withStops(deva))
  })

  it('nu păstrează altceva decât planul', () => {
    savePlan(withStops(deva))

    expect(Object.keys(localStorage)).toEqual([PLAN_STORAGE_KEY])
    expect(localStorage.getItem(PLAN_STORAGE_KEY)).not.toMatch(/token|email/i)
  })
})
