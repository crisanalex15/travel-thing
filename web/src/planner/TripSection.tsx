import { Checkbox, Chip, Group, NumberInput, Select, Stack, Switch, Text } from '@mantine/core'
import type { Dispatch } from 'react'
import { DecimalInput } from './DecimalInput'
import { CAR_LABELS, FUEL_LABELS } from './format'
import { CAR_TYPES, FUEL_TYPES, MAX_PEOPLE, type CarType, type FuelType, type PlanAction, type PlanState } from './plan'
import { MAX_CONSUMPTION, MIN_CONSUMPTION, type PlanErrors } from './validatePlan'

const options = <T extends string>(values: readonly T[], labels: Record<T, string>) =>
  values.map((value) => ({ value, label: labels[value] }))

/** Câmpurile „Mașina și drumul”: carburantul, consumul sau tipul mașinii, și împărțirea costului. */
export function TripSection({ plan, dispatch, errors }: { plan: PlanState; dispatch: Dispatch<PlanAction>; errors: PlanErrors }) {
  return (
      <Stack gap="sm">
        <div role="radiogroup" aria-labelledby="eticheta-carburant">
          <Text id="eticheta-carburant" fz="sm" fw={500} mb={6}>
            Carburant
          </Text>
          <Chip.Group
            multiple={false}
            value={plan.fuelType}
            onChange={(value) => dispatch({ type: 'set', field: 'fuelType', value: value as FuelType })}
          >
            <Group gap={6}>
              {FUEL_TYPES.map((fuel) => (
                <Chip key={fuel} value={fuel} type="radio" size="sm" variant="light">
                  {FUEL_LABELS[fuel]}
                </Chip>
              ))}
            </Group>
          </Chip.Group>
        </div>

        {plan.knowsConsumption ? (
          <DecimalInput
            label="Consum mediu (L/100 km)"
            value={plan.consumption}
            onChange={(value) => dispatch({ type: 'set', field: 'consumption', value })}
            min={MIN_CONSUMPTION}
            max={MAX_CONSUMPTION}
            decimalScale={1}
            error={errors.consumption}
          />
        ) : (
          <Select
            label="Tipul mașinii"
            description="Folosim un consum orientativ, marcat ca estimare."
            data={options(CAR_TYPES, CAR_LABELS)}
            value={plan.carType}
            onChange={(value) => value && dispatch({ type: 'set', field: 'carType', value: value as CarType })}
            allowDeselect={false}
          />
        )}
        <Checkbox
          label="Nu știu consumul"
          checked={!plan.knowsConsumption}
          onChange={(e) => dispatch({ type: 'set', field: 'knowsConsumption', value: !e.currentTarget.checked })}
        />

        <Switch
          label="Împart costul între persoane"
          description="De exemplu, cu prietenii. La o familie, de obicei nu."
          checked={plan.splitCost}
          onChange={(e) => dispatch({ type: 'set', field: 'splitCost', value: e.currentTarget.checked })}
        />
        {plan.splitCost ? (
          <NumberInput
            label="Persoane în mașină"
            value={plan.people}
            onChange={(value) => dispatch({ type: 'set', field: 'people', value: typeof value === 'number' ? value : 0 })}
            min={1}
            max={MAX_PEOPLE}
            allowDecimal={false}
            error={errors.people}
          />
        ) : null}
      </Stack>
  )
}
