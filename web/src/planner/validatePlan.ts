import { MAX_PEOPLE, type PlanState } from './plan'

export const MIN_CONSUMPTION = 1
export const MAX_CONSUMPTION = 50
export const MIN_PRICE = 3
export const MAX_PRICE = 20

/** Câmpurile din „Mașina și drumul”: o eroare aici deschide secțiunea. */
export const DETAIL_FIELDS = ['consumption', 'manualPrice', 'people'] as const

const MISSING: Record<(typeof DETAIL_FIELDS)[number], string> = {
  consumption: 'consumul',
  manualPrice: 'prețul carburantului',
  people: 'numărul de persoane',
}

/** Ce lipsește din „Mașina și drumul”, ca text: „consumul și datele drumului”; null dacă nimic. */
export function missingDetails(errors: PlanErrors): string | null {
  const missing = DETAIL_FIELDS.filter((field) => errors[field]).map((field) => MISSING[field])
  if (missing.length === 0) return null
  return missing.length === 1 ? missing[0] : `${missing.slice(0, -1).join(', ')} și ${missing.at(-1)}`
}

/** Cheile sunt câmpurile formularului: start, stops.0, end, consumption, manualPrice, people. */
export type PlanErrors = Record<string, string>

/** Verificarea dinaintea calculului (spec „web-planificare”, „Datele drumului”): fără erori, cererea pleacă. */
export function validatePlan(plan: PlanState): PlanErrors {
  const errors: PlanErrors = {}

  if (!plan.start) {
    errors.start = 'Alege punctul de plecare din listă.'
  }
  plan.stops.forEach((stop, index) => {
    if (!stop) {
      errors[`stops.${index}`] = 'Alege oprirea din listă sau șterge-o.'
    }
  })
  if (!plan.returnToStart && !plan.end) {
    errors.end = 'Alege punctul de sosire din listă.'
  }

  if (plan.knowsConsumption) {
    const c = plan.consumption
    if (c === null || c < MIN_CONSUMPTION || c > MAX_CONSUMPTION) {
      errors.consumption = `Introdu consumul (${MIN_CONSUMPTION}–${MAX_CONSUMPTION} L/100 km) sau bifează „Nu știu”.`
    }
  }

  if (plan.priceMode === 'manual') {
    const p = plan.manualPrice
    if (p === null || p < MIN_PRICE || p > MAX_PRICE) {
      errors.manualPrice = `Introdu un preț între ${MIN_PRICE} și ${MAX_PRICE} lei pe litru.`
    }
  }

  // Numărul de persoane contează doar când costul se împarte.
  if (plan.splitCost && (!Number.isInteger(plan.people) || plan.people < 1 || plan.people > MAX_PEOPLE)) {
    errors.people = `Între 1 și ${MAX_PEOPLE} persoane.`
  }

  return errors
}
