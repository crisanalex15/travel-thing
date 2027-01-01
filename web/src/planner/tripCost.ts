import type { FuelPrice } from './estimate'
import type { CarType, FuelType, PlanState } from './plan'

/**
 * Costul drumului, calculat în browser din distanța traseului și planul de acum (design, decizia 9),
 * ca o schimbare de consum, carburant, preț sau persoane să se vadă pe loc, fără cerere la server.
 * Formula și rotunjirea sunt cele din `TripCost.cs`; testele folosesc aceleași exemple ca cele de pe server.
 */
export interface TripCost {
  consumption: number
  consumptionIsEstimate: boolean
  liters: number
  pricePerLiter: number | null
  priceSource: 'average' | 'manual' | null
  priceUpdatedAt: string | null
  cost: number | null
  costMin: number | null
  costMax: number | null
  total: number | null
  /** Doar când costul se împarte. */
  perPerson: number | null
}

/**
 * Consumul orientativ (L/100 km), ca `TypicalConsumption` de pe server (design, decizia 6).
 * Premium folosește consumul carburantului obișnuit.
 */
const TYPICAL: Record<CarType, Record<'benzina' | 'motorina' | 'gpl', number>> = {
  small: { benzina: 6, motorina: 5, gpl: 7.5 },
  compact: { benzina: 7, motorina: 5.5, gpl: 8.5 },
  suv: { benzina: 9, motorina: 7, gpl: 11 },
}

export function typicalConsumption(carType: CarType, fuelType: FuelType): number {
  const standard = fuelType === 'benzinaPremium' ? 'benzina' : fuelType === 'motorinaPremium' ? 'motorina' : fuelType
  return TYPICAL[carType][standard]
}

/** Rotunjire la 2 zecimale, cu jumătatea în sus (ca `MidpointRounding.AwayFromZero`), fără zgomotul numerelor cu virgulă. */
export function round2(value: number): number {
  const scaled = Number((Math.abs(value) * 100).toPrecision(15))
  return (Math.sign(value) * Math.round(scaled)) / 100
}

/**
 * Costul pentru un plan cu datele complete (fără erori la consum, preț și persoane).
 * Fără preț (nici manual, nici mediu), costul, totalul și costul pe persoană lipsesc.
 */
export function tripCost(distanceMeters: number, plan: PlanState, prices: FuelPrice[] | undefined): TripCost {
  const consumptionIsEstimate = !plan.knowsConsumption
  const consumption = plan.knowsConsumption ? (plan.consumption ?? 0) : typicalConsumption(plan.carType, plan.fuelType)
  const liters = ((distanceMeters / 1000) * consumption) / 100
  const average = prices?.find((p) => p.fuelType === plan.fuelType)

  const base = { consumption, consumptionIsEstimate, liters: round2(liters) }
  const manual = plan.priceMode === 'manual' ? plan.manualPrice : null
  const price = manual ?? average?.averagePrice ?? null
  if (price === null) {
    return {
      ...base,
      pricePerLiter: null,
      priceSource: null,
      priceUpdatedAt: null,
      cost: null,
      costMin: null,
      costMax: null,
      total: null,
      perPerson: null,
    }
  }

  const exact = liters * price
  const byAverage = manual === null
  return {
    ...base,
    pricePerLiter: price,
    priceSource: byAverage ? 'average' : 'manual',
    priceUpdatedAt: byAverage ? (average?.updatedAt ?? null) : null,
    cost: round2(exact),
    costMin: byAverage && average?.minPrice != null ? round2(liters * average.minPrice) : null,
    costMax: byAverage && average?.maxPrice != null ? round2(liters * average.maxPrice) : null,
    // Rovinieta e amânată (cost 0), deci totalul e carburantul; rotunjirea se face o singură dată, din suma exactă.
    total: round2(exact),
    perPerson: plan.splitCost ? round2(exact / plan.people) : null,
  }
}
