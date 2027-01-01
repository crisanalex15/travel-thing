import { SegmentedControl } from '@mantine/core'
import type { RouteView } from './routeLegs'
import classes from './RouteViewToggle.module.css'

interface RouteViewToggleProps {
  value: RouteView
  onChange: (view: RouteView) => void
}

/**
 * „Pe hartă: Traseul | Dus | Întors”, deasupra hărții, la drumurile dus-întors cu opriri.
 * Opțiunea aleasă e plină; celelalte stau pe un fond gri, ca butoane de apăsat.
 */
export function RouteViewToggle({ value, onChange }: RouteViewToggleProps) {
  return (
    <div className={classes.toggle}>
      <span className={classes.label} aria-hidden>
        Pe hartă
      </span>
      <SegmentedControl
        aria-label="Ce arată harta"
        size="sm"
        radius="xl"
        color="itinerar.7"
        classNames={{ root: classes.track, label: classes.option }}
        value={value}
        onChange={(view) => onChange(view as RouteView)}
        data={[
          { value: 'traseul', label: 'Traseul' },
          { value: 'dus', label: 'Dus' },
          { value: 'intors', label: 'Întors' },
        ]}
      />
    </div>
  )
}
