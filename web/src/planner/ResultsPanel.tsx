import { Button, Text } from '@mantine/core'
import type { ReactNode } from 'react'
import type { components } from '../api/schema'
import { AnimatedNumber } from '../components/AnimatedNumber'
import type { PlacePoint } from '../maps/places'
import { isRoundTrip, legColor, legDirections } from '../maps/routeLegs'
import { formatDate, formatDuration, formatKm, formatLei, formatLiters, formatPricePerLiter } from './format'
import type { TripCost } from './tripCost'
import classes from './PlannerPage.module.css'

export type RouteResult = components['schemas']['RouteResponse']

/**
 * Traseul de pe bon: cel de acum, unul care se reface, unul vechi pentru că lipsesc puncte
 * sau unul vechi pentru că refacerea a eșuat (mesajul serverului apare deasupra).
 */
export type RouteStatus = 'current' | 'updating' | 'incomplete' | 'failed'

const Estimate = () => <span className={classes.estimate}> (estimare)</span>

const Lei = ({ value }: { value: number }) => <AnimatedNumber value={value} format={formatLei} />

/** Un rând de bon: eticheta și suma pe același rând, explicația dedesubt. */
function ReceiptRow({ label, amount, children }: { label: string; amount: ReactNode; children?: ReactNode }) {
  return (
    <div className={classes.receiptRow}>
      <div className={classes.receiptLine}>
        <dt className={classes.resultLabel}>{label}</dt>
        <dd className={classes.amount}>{amount}</dd>
      </div>
      {children ? <dd className={classes.receiptNote}>{children}</dd> : null}
    </div>
  )
}

function FuelNote({ cost, onManualPrice }: { cost: TripCost; onManualPrice: () => void }) {
  return (
    <>
      {formatLiters(cost.liters)} la {cost.consumption.toLocaleString('ro-RO')} L/100 km
      {cost.consumptionIsEstimate ? <Estimate /> : null}
      {cost.pricePerLiter === null ? (
        <>
          <Text component="span" display="block" fz="sm" c="orange.9" mt={6}>
            Lipsește prețul carburantului, deci costul nu se poate estima.
          </Text>
          <Button size="xs" variant="light" mt={6} onClick={onManualPrice}>
            Introdu prețul manual
          </Button>
        </>
      ) : (
        <>
          <br />
          {formatPricePerLiter(cost.pricePerLiter)}{' '}
          {cost.priceSource === 'manual'
            ? '(introdus de tine)'
            : `(media pe țară${cost.priceUpdatedAt ? ` din ${formatDate(cost.priceUpdatedAt)}` : ''})`}
          {cost.costMin != null && cost.costMax != null ? (
            <>
              <br />
              Între {formatLei(cost.costMin)} și {formatLei(cost.costMax)}, după prețul din județe
              <Estimate />
            </>
          ) : null}
        </>
      )}
    </>
  )
}

interface ResultsPanelProps {
  route: RouteResult
  /** Punctele traseului calculat, ca porțiunile să aibă nume. */
  points: PlacePoint[]
  routeStatus: RouteStatus
  /** Costul calculat în browser; null când datele drumului sunt incomplete. */
  cost: TripCost | null
  /** Ce lipsește din datele drumului, de exemplu „consumul”. */
  missing: string | null
  onManualPrice: () => void
}

/**
 * Rezultatele (spec „Harta și rezultatele”), ca un bon: traseul de la server, iar costul calculat în browser,
 * care se schimbă pe loc odată cu planul. Bulina fiecărei porțiuni are culoarea liniei ei de pe hartă.
 */
export function ResultsPanel({ route, points, routeStatus, cost, missing, onManualPrice }: ResultsPanelProps) {
  const directions = legDirections(route.legs.length, isRoundTrip(points))

  return (
    <div aria-label="Rezultatele planului" role="region">
      {routeStatus === 'updating' ? (
        <Text role="status" fz="sm" c="dimmed" mb="xs">
          Se reface traseul…
        </Text>
      ) : routeStatus === 'incomplete' ? (
        <Text role="status" fz="sm" c="orange.9" mb="xs">
          Traseul de mai jos e cel de dinainte. Alege toate punctele ca să-l refac.
        </Text>
      ) : routeStatus === 'failed' ? (
        <Text role="status" fz="sm" c="orange.9" mb="xs">
          Traseul de mai jos e cel de dinainte.
        </Text>
      ) : null}

      <p className={classes.tripFacts}>
        <span className={classes.bigFact}>
          <AnimatedNumber value={route.distanceKm} format={formatKm} />
        </span>
        <span>{formatDuration(route.durationMinutes)} la volan</span>
      </p>

      {route.legs.length > 1 ? (
        <ol className={classes.legs} aria-label="Porțiuni">
          {route.legs.map((leg, i) => (
            <li key={i} className={classes.leg}>
              <span
                className={classes.legDot}
                style={{ background: legColor(i) }}
                title={directions[i] === 'dus' ? 'Dus' : 'Întors'}
                aria-hidden
              />
              <span className={classes.legName}>
                {points[i]?.name ?? `Punctul ${i + 1}`} → {points[i + 1]?.name ?? `Punctul ${i + 2}`}
              </span>
              <span className={classes.legValue}>
                {formatKm(leg.distanceKm)}, {formatDuration(leg.durationMinutes)}
              </span>
            </li>
          ))}
        </ol>
      ) : null}

      <dl className={classes.receipt}>
        <ReceiptRow label="Carburant" amount={cost?.cost != null ? <Lei value={cost.cost} /> : '–'}>
          {cost ? (
            <FuelNote cost={cost} onManualPrice={onManualPrice} />
          ) : (
            <Text component="span" fz="sm" c="orange.9">
              Mai trebuie: {missing ?? 'datele drumului'}.
            </Text>
          )}
        </ReceiptRow>

        <div className={classes.totalRow}>
          <dt>Total</dt>
          <dd className={classes.amount}>{cost?.total != null ? <Lei value={cost.total} /> : '–'}</dd>
        </div>
      </dl>

      {cost?.perPerson != null ? (
        <div className={classes.perPerson}>
          <span className={classes.perPersonLabel}>Pe persoană</span>
          <span className={classes.perPersonValue}>
            <Lei value={cost.perPerson} />
          </span>
        </div>
      ) : null}
    </div>
  )
}
