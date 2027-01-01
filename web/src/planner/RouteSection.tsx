import { ActionIcon, Button, Checkbox, Group, Text } from '@mantine/core'
import { IconArrowDown, IconArrowUp, IconPlus, IconX } from '@tabler/icons-react'
import type { Dispatch, ReactNode } from 'react'
import { PlaceInput } from './PlaceInput'
import { MAX_STOPS, type PlanAction, type PlanState } from './plan'
import type { PlanErrors } from './validatePlan'
import classes from './PlannerPage.module.css'

type Marker = 'start' | 'stop' | 'end' | 'return' | 'add'

/**
 * Un rând pe linia traseului: marcajul (ca pe hartă: P, 1…n, S) și conținutul.
 * `line` e linia spre rândul următor: verde la dus, portocalie spre întoarcerea acasă.
 */
function Row({ marker, label, line, children }: { marker: Marker; label: string; line?: 'dus' | 'intors'; children: ReactNode }) {
  return (
    <li className={classes.routeRow} data-line={line}>
      <span className={classes.marker} data-marker={marker} aria-hidden>
        {label}
      </span>
      <div className={classes.routeContent}>{children}</div>
    </li>
  )
}

/** „Traseu”: plecarea, opririle (adaugă, mută, șterge), întoarcerea acasă sau sosirea, pe o singură linie. */
export function RouteSection({ plan, dispatch, errors }: { plan: PlanState; dispatch: Dispatch<PlanAction>; errors: PlanErrors }) {
  const full = plan.stops.length >= MAX_STOPS
  // Ca pe hartă: ultima porțiune e întorsul doar când există și opriri.
  const lastLine = plan.returnToStart && plan.stops.length > 0 ? 'intors' : 'dus'

  return (
    <section aria-labelledby="sectiune-traseu">
      <h2 id="sectiune-traseu" className={classes.sectionTitle}>
        Traseu
      </h2>
      <ol className={classes.route}>
        <Row marker="start" label="P" line="dus">
          <PlaceInput
            label="Plecare"
            hideLabel
            placeholder="De unde pleci?"
            value={plan.start}
            onChange={(point) => dispatch({ type: 'setStart', point })}
            error={errors.start}
          />
        </Row>

        {plan.stops.map((stop, index) => (
          <Row key={index} marker="stop" label={String(index + 1)} line="dus">
            <Group gap={4} align="flex-start" wrap="nowrap">
              <div style={{ flex: 1, minWidth: 0 }}>
                <PlaceInput
                  label={`Oprirea ${index + 1}`}
                  hideLabel
                  placeholder="Unde te oprești?"
                  value={stop}
                  onChange={(point) => dispatch({ type: 'setStop', index, point })}
                  error={errors[`stops.${index}`]}
                />
              </div>
              <Group gap={0} wrap="nowrap" mt={4}>
                <ActionIcon
                  variant="subtle"
                  color="gray"
                  size="md"
                  aria-label={`Mută oprirea ${index + 1} mai sus`}
                  disabled={index === 0}
                  onClick={() => dispatch({ type: 'moveStop', index, offset: -1 })}
                >
                  <IconArrowUp size={16} />
                </ActionIcon>
                <ActionIcon
                  variant="subtle"
                  color="gray"
                  size="md"
                  aria-label={`Mută oprirea ${index + 1} mai jos`}
                  disabled={index === plan.stops.length - 1}
                  onClick={() => dispatch({ type: 'moveStop', index, offset: 1 })}
                >
                  <IconArrowDown size={16} />
                </ActionIcon>
                <ActionIcon
                  variant="subtle"
                  color="red"
                  size="md"
                  aria-label={`Șterge oprirea ${index + 1}`}
                  onClick={() => dispatch({ type: 'removeStop', index })}
                >
                  <IconX size={16} />
                </ActionIcon>
              </Group>
            </Group>
          </Row>
        ))}

        <Row marker="add" label="" line={lastLine}>
          <Button
            variant="subtle"
            size="compact-sm"
            leftSection={<IconPlus size={16} />}
            onClick={() => dispatch({ type: 'addStop' })}
            disabled={full}
          >
            Adaugă o oprire
          </Button>
          {full ? (
            <Text fz="sm" c="dimmed" mt={4}>
              Un plan poate avea cel mult {MAX_STOPS} opriri.
            </Text>
          ) : null}
        </Row>

        {plan.returnToStart ? (
          <Row marker="return" label="P">
            <Text className={classes.returnText}>{plan.start ? `Înapoi în ${plan.start.name}` : 'Înapoi la plecare'}</Text>
          </Row>
        ) : (
          <Row marker="end" label="S">
            <PlaceInput
              label="Sosire"
              hideLabel
              placeholder="Unde ajungi?"
              value={plan.end}
              onChange={(point) => dispatch({ type: 'setEnd', point })}
              error={errors.end}
            />
          </Row>
        )}
      </ol>

      <Checkbox
        mt="sm"
        label="Mă întorc de unde am plecat"
        checked={plan.returnToStart}
        onChange={(e) => dispatch({ type: 'setReturnToStart', value: e.currentTarget.checked })}
      />
    </section>
  )
}
