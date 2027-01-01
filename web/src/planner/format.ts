import type { CarType, FuelType } from './plan'

export const FUEL_LABELS: Record<FuelType, string> = {
  benzina: 'Benzină',
  motorina: 'Motorină',
  gpl: 'GPL',
  benzinaPremium: 'Benzină premium',
  motorinaPremium: 'Motorină premium',
}

export const CAR_LABELS: Record<CarType, string> = {
  small: 'Mică',
  compact: 'Compactă',
  suv: 'SUV',
}

const lei = new Intl.NumberFormat('ro-RO', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
const oneDecimal = new Intl.NumberFormat('ro-RO', { maximumFractionDigits: 1 })

/** 1312.5 → „1.312,50 lei”. */
export function formatLei(value: number): string {
  return `${lei.format(value)} lei`
}

/** Prețul pe litru: „7,50 lei/L”. */
export function formatPricePerLiter(value: number): string {
  return `${lei.format(value)} lei/L`
}

export function formatKm(value: number): string {
  return `${oneDecimal.format(value)} km`
}

export function formatLiters(value: number): string {
  return `${oneDecimal.format(value)} L`
}

/** 1500 → „25 h”, 95 → „1 h 35 min”, 40 → „40 min”. */
export function formatDuration(minutes: number): string {
  const hours = Math.floor(minutes / 60)
  const rest = minutes % 60
  if (hours === 0) return `${rest} min`
  return rest === 0 ? `${hours} h` : `${hours} h ${rest} min`
}

/** „2026-12-15” → „15.12.2026”. */
export function formatDate(date: string): string {
  const [year, month, day] = date.split('-')
  return `${day}.${month}.${year}`
}
