import { Alert, Button, Divider, Stack, Text } from '@mantine/core'
import { useMediaQuery } from '@mantine/hooks'
import { useEffect, useMemo, useReducer, useState } from 'react'
import { problemOf } from '../api/problems'
import { AppHeader } from '../components/AppHeader'
import { mapsApiKey } from '../maps/config'
import { MapsProvider } from '../maps/MapsProvider'
import { RouteMap, type MapInset } from '../maps/RouteMap'
import { RouteViewToggle } from '../maps/RouteViewToggle'
import type { PlacePoint } from '../maps/places'
import { hasReturnLeg, isRoundTrip, routePaths, type RouteView } from '../maps/routeLegs'
import { toRouteRequest, useEstimate, useFuelPrices } from './estimate'
import { chosenPoints, loadPlan, planReducer, routePoints, savePlan, type PlanState } from './plan'
import { PlaceInput } from './PlaceInput'
import { ResultsPanel, type RouteResult, type RouteStatus } from './ResultsPanel'
import { RouteSection } from './RouteSection'
import { TripDetails } from './TripDetails'
import { tripCost } from './tripCost'
import { missingDetails, validatePlan, type PlanErrors } from './validatePlan'
import classes from './PlannerPage.module.css'

/** Traseul calculat de server pentru niște puncte; costul se calculează în browser, din planul de acum. */
interface Calculation {
  route: RouteResult
  points: PlacePoint[]
  /** Punctele, ca JSON: dacă punctele de acum dau alt JSON, traseul trebuie refăcut. */
  routeKey: string
}

/** Cât se așteaptă după o schimbare de traseu până la cererea nouă, ca mutările repetate să facă o singură cerere. */
const ROUTE_DELAY_MS = 700

/** Câmpurile fără de care costul nu se poate calcula; datele drumului nu-l schimbă (rovinieta e amânată). */
const COST_FIELDS = ['consumption', 'manualPrice', 'people'] as const

// Trebuie să se potrivească cu `.panel` și `.results` din CSS.
const EDGE = 16
const PANEL_WIDTH = 384
const RESULTS_WIDTH = 360

/** Traseul a început: există plecarea, o oprire sau o sosire aleasă separat. */
const routeStarted = (plan: PlanState) => plan.start !== null || plan.stops.length > 0 || !plan.returnToStart

/** Detaliile se deschid singure când le lipsește ceva (de exemplu consumul, la primul plan). */
const detailsIncomplete = (plan: PlanState) => missingDetails(validatePlan(plan)) !== null

/**
 * Planificarea (`/`, publică), design, decizia 9: harta pe tot ecranul, iar deasupra ei
 * panoul planului, care crește odată cu planul, și bonul cu costul, după calcul.
 */
export function PlannerPage() {
  const [plan, dispatch] = useReducer(planReducer, undefined, () => loadPlan())
  const [errors, setErrors] = useState<PlanErrors>({})
  const [calculation, setCalculation] = useState<Calculation | null>(null)
  const [view, setView] = useState<RouteView>('traseul')
  const [detailsOpen, setDetailsOpen] = useState(() => detailsIncomplete(plan))
  const estimate = useEstimate()
  const prices = useFuelPrices()
  /** Traseul a cărui refacere a eșuat: nu se mai cere singur până nu se schimbă punctele. */
  const [failedKey, setFailedKey] = useState<string | null>(null)
  const wide = useMediaQuery('(min-width: 900px)') ?? false

  useEffect(() => savePlan(plan), [plan])

  const points = useMemo(() => routePoints(plan), [plan])
  const routeKey = points ? JSON.stringify(points) : null
  const problem = estimate.isError ? problemOf(estimate.error) : null
  const shownErrors = { ...problem?.fieldErrors, ...errors }
  const pending = useMemo(() => validatePlan(plan), [plan])

  const requestRoute = (targets: PlacePoint[], key: string) => {
    estimate.mutate(toRouteRequest(targets), {
      onSuccess: (result) => {
        if (result) {
          setCalculation({ route: result.route, points: targets, routeKey: key })
          setFailedKey(null)
        }
      },
      onError: () => setFailedKey(key),
    })
  }

  const calculate = () => {
    const found = validatePlan(plan)
    setErrors(found)
    if (missingDetails(found)) {
      setDetailsOpen(true)
    }
    if (Object.keys(found).length > 0 || !points || !routeKey) {
      return
    }
    // Costul se calculează în browser; serverul e întrebat doar când traseul e altul decât cel știut.
    if (calculation?.routeKey !== routeKey) {
      setView('traseul')
      requestRoute(points, routeKey)
    }
  }

  // După primul calcul, o schimbare de traseu (oprire adăugată, mutată, ștearsă) se reface singură.
  const needsRoute = !!calculation && !!points && !!routeKey && routeKey !== calculation.routeKey && routeKey !== failedKey
  useEffect(() => {
    if (!needsRoute || !points || !routeKey) {
      return
    }
    const timer = setTimeout(() => requestRoute(points, routeKey), ROUTE_DELAY_MS)
    return () => clearTimeout(timer)
    // requestRoute se schimbă la fiecare randare; cererea depinde doar de puncte.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [needsRoute, routeKey])

  const newPlan = () => {
    dispatch({ type: 'reset' })
    setErrors({})
    setCalculation(null)
    setFailedKey(null)
    setDetailsOpen(true)
    estimate.reset()
  }

  const started = routeStarted(plan)
  const routeStatus: RouteStatus =
    !calculation || routeKey === calculation.routeKey
      ? 'current'
      : !routeKey
        ? 'incomplete'
        : routeKey === failedKey
          ? 'failed'
          : 'updating'
  // Cu puncte lipsă, harta arată punctele alese, fără traseul vechi; altfel traseul știut, până vine cel nou.
  const shown = calculation && routeStatus !== 'incomplete' ? calculation : null
  const mapPoints = shown ? shown.points : chosenPoints(plan)
  const roundTrip = shown ? isRoundTrip(shown.points) : false
  const paths = shown ? routePaths(shown.route, roundTrip, view) : []
  const showToggle = !!shown && !!mapsApiKey() && hasReturnLeg(shown.route.legs.length, roundTrip)

  const costErrors = Object.fromEntries(COST_FIELDS.filter((f) => pending[f]).map((f) => [f, pending[f]])) as PlanErrors
  const costMissing = missingDetails(costErrors)
  const cost = calculation && !costMissing ? tripCost(calculation.route.distanceMeters, plan, prices.data) : null
  const showResults = calculation !== null || !!problem?.message
  const inset: MapInset | undefined = wide
    ? { top: EDGE, bottom: EDGE, left: EDGE + PANEL_WIDTH, right: showResults ? EDGE + RESULTS_WIDTH : 0 }
    : undefined

  return (
    <MapsProvider>
      <div className={classes.page}>
        <AppHeader fluid />
        <main className={classes.stage}>
          <div className={classes.mapLayer}>
            <RouteMap points={mapPoints} paths={paths} inset={inset} />
            {showToggle ? (
              <div className={classes.viewToggle}>
                <RouteViewToggle value={view} onChange={setView} />
              </div>
            ) : null}
          </div>

          <aside className={classes.panel} aria-label="Planul drumului">
            <div className={classes.panelHeader}>
              <h1 className={classes.title}>Planifică un drum</h1>
              {started || calculation ? (
                <Button variant="subtle" color="gray" size="compact-sm" onClick={newPlan}>
                  Plan nou
                </Button>
              ) : null}
            </div>

            <div className={classes.panelBody}>
              {started ? (
                <Stack gap="lg">
                  <RouteSection plan={plan} dispatch={dispatch} errors={shownErrors} />
                  <Divider color="#e2e8e3" />
                  <TripDetails
                    plan={plan}
                    dispatch={dispatch}
                    errors={shownErrors}
                    pending={pending}
                    opened={detailsOpen}
                    onToggle={() => setDetailsOpen((open) => !open)}
                  />
                </Stack>
              ) : (
                <section aria-labelledby="sectiune-plecare">
                  <h2 id="sectiune-plecare" className={classes.startQuestion}>
                    Unde pleci?
                  </h2>
                  <PlaceInput
                    label="Plecare"
                    hideLabel
                    value={plan.start}
                    onChange={(point) => dispatch({ type: 'setStart', point })}
                  />
                  <Text fz="sm" c="dimmed" mt="sm">
                    Apoi adaugi opririle, iar la final vezi traseul și cât te costă carburantul.
                  </Text>
                </section>
              )}
            </div>

            {started ? (
              <div className={classes.panelFooter}>
                <Button size="md" fullWidth onClick={calculate} loading={estimate.isPending}>
                  Calculează
                </Button>
              </div>
            ) : null}
          </aside>

          {showResults ? (
            <section className={classes.results} aria-labelledby="titlu-rezultate">
              <h2 id="titlu-rezultate" className={classes.sectionTitle}>
                Costul drumului
              </h2>
              {problem?.message ? (
                <Alert color="red" variant="light" role="alert" mb="sm">
                  {problem.message}
                </Alert>
              ) : null}
              {calculation ? (
                <ResultsPanel
                  route={calculation.route}
                  points={calculation.points}
                  routeStatus={routeStatus}
                  cost={cost}
                  missing={costMissing}
                  onManualPrice={() => {
                    dispatch({ type: 'set', field: 'priceMode', value: 'manual' })
                    setDetailsOpen(true)
                  }}
                />
              ) : null}
            </section>
          ) : null}
        </main>
      </div>
    </MapsProvider>
  )
}
