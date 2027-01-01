import { useMutation, useQuery } from '@tanstack/react-query'
import { api } from '../api/client'
import { expectOk } from '../api/problems'
import type { components } from '../api/schema'
import type { PlacePoint } from '../maps/places'
import { today } from './plan'

export type EstimateRequest = components['schemas']['TripEstimateRequestDto']
export type EstimateResponse = components['schemas']['TripEstimateResponse']
export type FuelPrice = components['schemas']['FuelPriceResponse']

/** Câmpurile formularului pe care pot ajunge erorile serverului (restul apar deasupra rezultatelor). */
export const SERVER_FIELDS = ['start', 'end', 'stops', 'consumption', 'manualPrice', 'people'] as const
const SERVER_RENAME = { fuelPrice: 'manualPrice', carType: 'consumption' }

const toPoint = (p: PlacePoint) => ({ name: p.name, lat: p.lat, lng: p.lng, placeId: p.placeId ?? null })

/**
 * Cererea pentru traseul prin punctele date. Web-ul ia din răspuns doar traseul: costul îl calculează
 * în browser (`tripCost`), ca o schimbare de consum sau de preț să nu mai ceară server (design, decizia 9).
 * De aceea câmpurile de cost sunt neutre, iar un consum încă necompletat nu blochează refacerea traseului.
 * Datele drumului nu schimbă traseul sau costul, deci se trimite ziua de azi; rovinieta e dată drept valabilă.
 */
export function toRouteRequest(points: PlacePoint[]): EstimateRequest {
  const day = today()
  return {
    start: toPoint(points[0]),
    stops: points.slice(1, -1).map(toPoint),
    end: toPoint(points[points.length - 1]),
    fuelType: 'benzina',
    consumption: null,
    carType: 'compact',
    fuelPrice: null,
    people: 1,
    departureDate: day,
    returnDate: day,
    hasValidVignette: true,
    emissionClass: 'euroVI',
  }
}

/** Prețurile medii (GET /api/fuel-prices); se schimbă o dată pe zi, deci rămân proaspete o oră. */
export function useFuelPrices() {
  return useQuery({
    queryKey: ['fuel-prices'],
    queryFn: () => expectOk(api.GET('/api/fuel-prices')),
    staleTime: 60 * 60 * 1000,
  })
}

/** Calculul planului (POST /api/trip-plans/estimate); erorile sunt FormProblem. */
export function useEstimate() {
  return useMutation({
    mutationFn: (body: EstimateRequest) =>
      expectOk(api.POST('/api/trip-plans/estimate', { body }), SERVER_FIELDS, SERVER_RENAME),
  })
}
