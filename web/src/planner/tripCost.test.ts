import { describe, expect, it } from 'vitest'
import type { FuelPrice } from './estimate'
import { emptyPlan, type PlanState } from './plan'
import { round2, tripCost, typicalConsumption } from './tripCost'

const BENZINA: FuelPrice = {
  fuelType: 'benzina',
  averagePrice: 7.5,
  minPrice: 7.2,
  maxPrice: 7.9,
  countyCount: 42,
  updatedAt: '2026-12-15',
  source: 'statistics',
  isStale: false,
}

const plan = (changes: Partial<PlanState> = {}): PlanState => ({ ...emptyPlan(), consumption: 7, ...changes })

describe('costul în browser, ca pe server', () => {
  it('exemplul din spec: 2.500 km × 7 L × 7,50 lei = 1.312,50 lei, cu intervalul pe județe', () => {
    const cost = tripCost(2_500_000, plan(), [BENZINA])

    expect(cost).toMatchObject({
      liters: 175,
      pricePerLiter: 7.5,
      priceSource: 'average',
      priceUpdatedAt: '2026-12-15',
      cost: 1312.5,
      costMin: 1260,
      costMax: 1382.5,
      total: 1312.5,
      perPerson: null,
    })
  })

  it('împărțit la 4 persoane: 328,13 lei, rotunjit o singură dată', () => {
    expect(tripCost(2_500_000, plan({ splitCost: true, people: 4 }), [BENZINA]).perPerson).toBe(328.13)
  })

  it('preț manual: fără interval și fără data prețului', () => {
    expect(tripCost(2_500_000, plan({ priceMode: 'manual', manualPrice: 8 }), [BENZINA])).toMatchObject({
      pricePerLiter: 8,
      priceSource: 'manual',
      priceUpdatedAt: null,
      cost: 1400,
      costMin: null,
      costMax: null,
    })
  })

  it('„Nu știu” consumul: consumul orientativ, marcat ca estimare', () => {
    const cost = tripCost(100_000, plan({ knowsConsumption: false, carType: 'suv', fuelType: 'motorinaPremium' }), [])

    expect(cost).toMatchObject({ consumption: 7, consumptionIsEstimate: true, liters: 7 })
  })

  it('fără preț mediu și fără preț manual: costul lipsește', () => {
    expect(tripCost(2_500_000, plan(), [])).toMatchObject({ liters: 175, cost: null, total: null, perPerson: null })
  })

  it('consumul orientativ, ca tabelul de pe server', () => {
    expect(typicalConsumption('small', 'benzina')).toBe(6)
    expect(typicalConsumption('compact', 'gpl')).toBe(8.5)
    expect(typicalConsumption('suv', 'benzinaPremium')).toBe(9)
  })

  it('rotunjirea: jumătatea în sus, fără zgomotul numerelor cu virgulă', () => {
    expect(round2(328.125)).toBe(328.13)
    expect(round2(1.005)).toBe(1.01)
    expect(round2(0.1 + 0.2)).toBe(0.3)
  })
})
