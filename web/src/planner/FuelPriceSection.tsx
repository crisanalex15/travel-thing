import { Alert, Loader, SegmentedControl, Stack, Text } from '@mantine/core'
import { DecimalInput } from './DecimalInput'
import type { Dispatch } from 'react'
import { formatDate, formatPricePerLiter, FUEL_LABELS } from './format'
import { useFuelPrices } from './estimate'
import type { PlanAction, PlanState } from './plan'
import { MAX_PRICE, MIN_PRICE, type PlanErrors } from './validatePlan'
import classes from './PlannerPage.module.css'

/** „Preț carburant”: media pe țară (cu data și intervalul pe județe) sau prețul introdus. */
export function FuelPriceSection({ plan, dispatch, errors }: { plan: PlanState; dispatch: Dispatch<PlanAction>; errors: PlanErrors }) {
  const prices = useFuelPrices()
  const price = prices.data?.find((p) => p.fuelType === plan.fuelType)

  return (
    <section aria-labelledby="sectiune-pret">
      <h3 id="sectiune-pret" className={classes.subTitle}>
        Preț carburant
      </h3>
      <Stack gap="sm">
        <SegmentedControl
          fullWidth
          aria-label="Prețul carburantului"
          value={plan.priceMode}
          onChange={(value) => dispatch({ type: 'set', field: 'priceMode', value: value as 'auto' | 'manual' })}
          data={[
            { value: 'auto', label: 'Automat' },
            { value: 'manual', label: 'Introdus de mine' },
          ]}
        />

        {plan.priceMode === 'manual' ? (
          <DecimalInput
            label="Preț (lei/L)"
            value={plan.manualPrice}
            onChange={(value) => dispatch({ type: 'set', field: 'manualPrice', value })}
            min={MIN_PRICE}
            max={MAX_PRICE}
            decimalScale={2}
            error={errors.manualPrice}
          />
        ) : prices.isPending ? (
          <Loader size="sm" aria-label="Se încarcă prețurile" />
        ) : prices.isError ? (
          <Alert color="red" variant="light">
            Prețurile medii nu s-au putut încărca. Poți introduce prețul manual.
          </Alert>
        ) : price?.averagePrice != null ? (
          <Stack gap={2} data-testid="pret-automat">
            <Text fw={600} fz="lg">
              {formatPricePerLiter(price.averagePrice)}
            </Text>
            <Text fz="sm" c="dimmed">
              Media pe țară pentru {FUEL_LABELS[plan.fuelType].toLowerCase()}
              {price.updatedAt ? `, actualizată la ${formatDate(price.updatedAt)}` : ''}.
            </Text>
            {price.minPrice != null && price.maxPrice != null ? (
              <Text fz="sm" c="dimmed">
                În județe: între {formatPricePerLiter(price.minPrice)} și {formatPricePerLiter(price.maxPrice)}.
              </Text>
            ) : null}
            {price.isStale ? (
              <Text fz="sm" c="orange.8">
                Prețul are mai mult de 3 zile; poate nu mai e de actualitate.
              </Text>
            ) : null}
          </Stack>
        ) : (
          <Alert color="yellow" variant="light">
            Prețul mediu pentru {FUEL_LABELS[plan.fuelType].toLowerCase()} lipsește. Poți introduce prețul manual.
          </Alert>
        )}
      </Stack>
    </section>
  )
}
