import { Button, Divider, Stack, Text } from '@mantine/core'
import { IconCoin, IconGasStation, IconUsers } from '@tabler/icons-react'
import type { Dispatch, ReactNode } from 'react'
import { useFuelPrices } from './estimate'
import { FuelPriceSection } from './FuelPriceSection'
import { CAR_LABELS, formatPricePerLiter, FUEL_LABELS } from './format'
import type { PlanAction, PlanState } from './plan'
import { TripSection } from './TripSection'
import { missingDetails, type PlanErrors } from './validatePlan'
import classes from './PlannerPage.module.css'

function Line({ icon, children }: { icon: ReactNode; children: ReactNode }) {
  return (
    <li className={classes.summaryLine}>
      <span className={classes.summaryIcon} aria-hidden>
        {icon}
      </span>
      <span>{children}</span>
    </li>
  )
}

function Summary({ plan, missing }: { plan: PlanState; missing: string | null }) {
  const prices = useFuelPrices()
  const average = prices.data?.find((p) => p.fuelType === plan.fuelType)?.averagePrice

  const consumption = plan.knowsConsumption
    ? plan.consumption !== null
      ? `${plan.consumption.toLocaleString('ro-RO')} L/100 km`
      : null
    : `consum orientativ, mașină ${CAR_LABELS[plan.carType].toLowerCase()}`
  const price =
    plan.priceMode === 'manual'
      ? plan.manualPrice !== null
        ? `${formatPricePerLiter(plan.manualPrice)}, introdus de tine`
        : null
      : average != null
        ? `${formatPricePerLiter(average)}, media pe țară`
        : 'media pe țară lipsește'

  return (
    <>
      <ul className={classes.summary}>
        <Line icon={<IconGasStation size={16} />}>
          {FUEL_LABELS[plan.fuelType]}
          {consumption ? `, ${consumption}` : null}
        </Line>
        <Line icon={<IconUsers size={16} />}>
          {plan.splitCost
            ? `Costul împărțit la ${plan.people} ${plan.people === 1 ? 'persoană' : 'persoane'}`
            : 'Costul neîmpărțit'}
        </Line>
        {price ? <Line icon={<IconCoin size={16} />}>Preț: {price}</Line> : null}
      </ul>
      {missing ? (
        <Text fz="sm" c="orange.9" mt={6}>
          Mai trebuie: {missing}.
        </Text>
      ) : null}
    </>
  )
}

interface TripDetailsProps {
  plan: PlanState
  dispatch: Dispatch<PlanAction>
  /** Erorile arătate (după „Calculează”). */
  errors: PlanErrors
  /** Erorile de acum ale planului, pentru „Mai trebuie: …”. */
  pending: PlanErrors
  opened: boolean
  onToggle: () => void
}

/** „Mașina și drumul”: un rezumat, iar „Modifică” deschide câmpurile pe loc (design, decizia 9). */
export function TripDetails({ plan, dispatch, errors, pending, opened, onToggle }: TripDetailsProps) {
  return (
    <section aria-labelledby="sectiune-masina">
      <div className={classes.sectionHead}>
        <h2 id="sectiune-masina" className={classes.sectionTitle}>
          Mașina și drumul
        </h2>
        <Button variant="subtle" size="compact-sm" onClick={onToggle} aria-expanded={opened}>
          {opened ? 'Gata' : 'Modifică'}
        </Button>
      </div>
      {opened ? (
        <Stack gap="lg">
          <TripSection plan={plan} dispatch={dispatch} errors={errors} />
          <Divider />
          <FuelPriceSection plan={plan} dispatch={dispatch} errors={errors} />
        </Stack>
      ) : (
        <Summary plan={plan} missing={missingDetails(pending)} />
      )}
    </section>
  )
}
