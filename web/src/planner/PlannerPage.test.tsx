import { screen, waitFor, within } from '@testing-library/react'
import type { UserEvent } from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { legColor } from '../maps/routeLegs'
import { renderApp } from '../test/render'
import { problem, server } from '../test/server'
import type { EstimateRequest, EstimateResponse, FuelPrice } from './estimate'
import { emptyPlan, PLAN_STORAGE_KEY, type PlanState } from './plan'
import { fakePlaceSearch, PLACES } from './testPlaces'

const FUEL_PRICES: FuelPrice[] = [
  { fuelType: 'benzina', averagePrice: 7.5, minPrice: 7.2, maxPrice: 7.9, countyCount: 42, updatedAt: '2026-12-15', source: 'statistics', isStale: false },
  { fuelType: 'motorina', averagePrice: 7.8, minPrice: null, maxPrice: null, countyCount: 0, updatedAt: '2026-12-15', source: 'statistics', isStale: false },
  { fuelType: 'gpl', averagePrice: null, minPrice: null, maxPrice: null, countyCount: 0, updatedAt: null, source: null, isStale: false },
  { fuelType: 'benzinaPremium', averagePrice: null, minPrice: null, maxPrice: null, countyCount: 0, updatedAt: null, source: null, isStale: false },
  { fuelType: 'motorinaPremium', averagePrice: null, minPrice: null, maxPrice: null, countyCount: 0, updatedAt: null, source: null, isStale: false },
]

const RESULT: EstimateResponse = {
  route: {
    distanceKm: 2500,
    distanceMeters: 2_500_000,
    durationMinutes: 1500,
    polyline: 'abc',
    legs: [
      { distanceKm: 150, durationMinutes: 100, polyline: 'a' },
      { distanceKm: 128, durationMinutes: 90, polyline: 'b' },
      { distanceKm: 2222, durationMinutes: 1310, polyline: 'c' },
    ],
  },
  fuel: {
    consumption: 7,
    consumptionIsEstimate: false,
    liters: 175,
    pricePerLiter: 7.5,
    priceSource: 'average',
    priceUpdatedAt: '2026-12-15',
    cost: 1312.5,
    costMin: 1260,
    costMax: 1382.5,
    missingPrice: false,
  },
  vignette: { days: 4, variant: null, cost: 0, pricesCheckedOn: '2026-12-16' },
  total: 1312.5,
  perPerson: 328.13,
}

/** Un backend de planificare care ține minte cererile de calcul. */
function backend(respond: () => Response = () => HttpResponse.json(RESULT)) {
  const requests: EstimateRequest[] = []
  server.use(
    http.get('/api/fuel-prices', () => HttpResponse.json(FUEL_PRICES)),
    http.post('/api/trip-plans/estimate', async ({ request }) => {
      requests.push((await request.json()) as EstimateRequest)
      return respond()
    }),
  )
  return requests
}

/** Un plan gata de calculat: Arad → Deva → Sibiu → Arad, 7 L/100 km, costul împărțit la 4 persoane. */
function savedPlan(changes: Partial<PlanState> = {}) {
  const plan: PlanState = {
    ...emptyPlan(),
    start: PLACES.Arad,
    stops: [PLACES.Deva, PLACES.Sibiu],
    consumption: 7,
    splitCost: true,
    people: 4,
    ...changes,
  }
  localStorage.setItem(PLAN_STORAGE_KEY, JSON.stringify(plan))
  return plan
}

function openPlanner() {
  return renderApp('/', { placeSearch: fakePlaceSearch() })
}

async function choosePlace(user: UserEvent, label: string | RegExp, name: string) {
  const input = screen.getByRole('combobox', { name: label })
  await user.clear(input)
  await user.type(input, name.slice(0, 3))
  await user.click(await screen.findByRole('option', { name: `${name}, România` }))
  // După plecare, panoul crește și câmpul e redesenat pe linia traseului: se caută din nou.
  await waitFor(() => expect(screen.getByRole('combobox', { name: label })).toHaveValue(name))
}

const calculate = (user: UserEvent) => user.click(screen.getByRole('button', { name: 'Calculează' }))

/** Deschide „Mașina și drumul”, strânsă într-un rezumat când nu-i lipsește nimic. */
/** jsdom citește culorile din `style` ca rgb(…). */
const hexToRgb = (hex: string) => `rgb(${[1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16)).join(', ')})`

const openDetails = async (user: UserEvent) => user.click(await screen.findByRole('button', { name: 'Modifică' }))

describe('pagina de planificare', () => {
  it('vizitator fără cont: formularul, harta (fără cheie, mesajul) și linkul de autentificare', async () => {
    backend()
    openPlanner()

    expect(await screen.findByRole('heading', { name: 'Planifică un drum' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Unde pleci?' })).toBeInTheDocument()
    expect(screen.getByText('Harta nu e configurată')).toBeInTheDocument()
    expect(await screen.findByRole('link', { name: 'Autentificare' })).toBeInTheDocument()
  })

  it('primul pas: doar „Unde pleci?”; după plecare apar traseul, detaliile și „Calculează”', async () => {
    backend()
    const { user } = openPlanner()

    await screen.findByRole('heading', { name: 'Unde pleci?' })
    expect(screen.queryByRole('heading', { name: 'Traseu' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Calculează' })).not.toBeInTheDocument()

    await choosePlace(user, 'Plecare', 'Arad')

    expect(screen.getByRole('heading', { name: 'Traseu' })).toBeInTheDocument()
    expect(screen.getByText('Înapoi în Arad')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Mașina și drumul' })).toBeInTheDocument()
    // Consumul lipsește, deci detaliile sunt deja deschise.
    expect(screen.getByRole('textbox', { name: 'Consum mediu (L/100 km)' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Calculează' })).toBeInTheDocument()
  })

  it('plan complet la revenire: detaliile apar ca rezumat', async () => {
    backend()
    savedPlan()
    const { user } = openPlanner()

    const details = (await screen.findByRole('heading', { name: 'Mașina și drumul' })).closest('section')!
    expect(details).toHaveTextContent('Benzină, 7 L/100 km')
    expect(details).not.toHaveTextContent(/plecare|întoarcere/i)
    expect(details).toHaveTextContent('Costul împărțit la 4 persoane')
    expect(details).not.toHaveTextContent(/rovinietă/i)
    expect(await within(details).findByText(/7,50 lei\/L, media pe țară/)).toBeInTheDocument()
    expect(screen.queryByRole('textbox', { name: 'Consum mediu (L/100 km)' })).not.toBeInTheDocument()

    await openDetails(user)
    expect(screen.getByRole('textbox', { name: 'Consum mediu (L/100 km)' })).toHaveValue('7')
  })
})

describe('traseul', () => {
  it('plecare cu întoarcere acasă: traseul se termină tot în Arad', async () => {
    const requests = backend()
    const { user } = openPlanner()

    await choosePlace(user, 'Plecare', 'Arad')
    await user.type(screen.getByRole('textbox', { name: 'Consum mediu (L/100 km)' }), '7')
    await calculate(user)

    await waitFor(() => expect(requests).toHaveLength(1))
    expect(requests[0].start?.name).toBe('Arad')
    expect(requests[0].end?.name).toBe('Arad')
    expect(requests[0].stops).toEqual([])
  })

  it('altă sosire: debifează întoarcerea și alege Cluj', async () => {
    const requests = backend()
    savedPlan({ stops: [] })
    const { user } = openPlanner()

    await screen.findByRole('heading', { name: 'Traseu' })
    await user.click(screen.getByRole('checkbox', { name: 'Mă întorc de unde am plecat' }))
    await choosePlace(user, 'Sosire', 'Cluj-Napoca')
    await calculate(user)

    await waitFor(() => expect(requests).toHaveLength(1))
    expect(requests[0].end?.name).toBe('Cluj-Napoca')
  })

  it('reordonarea opririlor: următorul calcul trece prin ele în noua ordine', async () => {
    const requests = backend()
    savedPlan()
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    await user.click(screen.getByRole('button', { name: 'Mută oprirea 2 mai sus' }))
    await calculate(user)

    await waitFor(() => expect(requests).toHaveLength(1))
    expect(requests[0].stops?.map((s) => s.name)).toEqual(['Sibiu', 'Deva'])
  })

  it('fără cheie de hartă: pinul pe hartă lipsește', async () => {
    backend()
    openPlanner()

    await screen.findByRole('combobox', { name: 'Plecare' })
    expect(screen.queryByRole('button', { name: 'Alege plecare pe hartă' })).not.toBeInTheDocument()
  })

  it('adaugă și șterge opriri', async () => {
    backend()
    savedPlan({ stops: [] })
    const { user } = openPlanner()

    await user.click(await screen.findByRole('button', { name: 'Adaugă o oprire' }))
    await choosePlace(user, 'Oprirea 1', 'Deva')
    await user.click(screen.getByRole('button', { name: 'Șterge oprirea 1' }))

    expect(screen.queryByRole('combobox', { name: 'Oprirea 1' })).not.toBeInTheDocument()
  })

  it('limita de opriri: după 10, nu se mai pot adăuga și spune de ce', async () => {
    backend()
    savedPlan({ stops: [] })
    const { user } = openPlanner()
    const add = await screen.findByRole('button', { name: 'Adaugă o oprire' })

    for (let i = 0; i < 10; i++) {
      await user.click(add)
    }

    expect(screen.getAllByRole('combobox', { name: /^Oprirea \d+$/ })).toHaveLength(10)
    expect(add).toBeDisabled()
    expect(screen.getByText('Un plan poate avea cel mult 10 opriri.')).toBeInTheDocument()
  })
})

describe('mașina, drumul și prețul', () => {
  it('date incomplete: eroarea apare lângă plecare, iar cererea nu pleacă', async () => {
    const requests = backend()
    savedPlan({ start: null, stops: [PLACES.Deva], consumption: null })
    const { user } = openPlanner()

    await screen.findByRole('heading', { name: 'Traseu' })
    await calculate(user)

    expect(await screen.findByText('Alege punctul de plecare din listă.')).toBeInTheDocument()
    expect(screen.getByText(/Introdu consumul/)).toBeInTheDocument()
    expect(requests).toHaveLength(0)
  })

  it('o oprire goală nu pleacă la server', async () => {
    const requests = backend()
    savedPlan({ stops: [PLACES.Deva, null] })
    const { user } = openPlanner()

    await screen.findByDisplayValue('Deva')
    await calculate(user)

    expect(await screen.findByText('Alege oprirea din listă sau șterge-o.')).toBeInTheDocument()
    expect(requests).toHaveLength(0)
  })

  it('consum necunoscut: câmpul de consum dispare și se cere tipul mașinii', async () => {
    const requests = backend()
    savedPlan()
    const { user } = openPlanner()

    await openDetails(user)
    await user.click(screen.getByRole('checkbox', { name: 'Nu știu consumul' }))

    expect(screen.queryByRole('textbox', { name: 'Consum mediu (L/100 km)' })).not.toBeInTheDocument()
    expect(screen.getByRole('combobox', { name: 'Tipul mașinii' })).toHaveValue('Compactă')
    await calculate(user)

    // Compactă pe benzină: 7 L/100 km, calculat în browser.
    const results = await screen.findByLabelText('Rezultatele planului')
    expect(results).toHaveTextContent('175 L la 7 L/100 km (estimare)')
    expect(requests).toHaveLength(1)
  })

  it('preț automat: media carburantului ales, cu data și intervalul', async () => {
    backend()
    savedPlan()
    const { user } = openPlanner()
    await openDetails(user)

    const price = await screen.findByTestId('pret-automat')
    expect(price).toHaveTextContent('7,50 lei/L')
    expect(price).toHaveTextContent('15.12.2026')
    expect(price).toHaveTextContent('între 7,20 lei/L și 7,90 lei/L')
  })

  it('preț automat lipsă (GPL): propune prețul manual', async () => {
    backend()
    savedPlan({ fuelType: 'gpl' })
    const { user } = openPlanner()
    await openDetails(user)

    expect(await screen.findByText(/Prețul mediu pentru gpl lipsește/)).toBeInTheDocument()
  })

  it('preț manual: costul folosește 8 lei pe litru', async () => {
    backend()
    savedPlan()
    const { user } = openPlanner()

    await openDetails(user)
    await user.click(screen.getByRole('radio', { name: 'Introdus de mine' }))
    await user.type(screen.getByRole('textbox', { name: 'Preț (lei/L)' }), '8')
    await calculate(user)

    const results = await screen.findByLabelText('Rezultatele planului')
    expect(results).toHaveTextContent('8,00 lei/L (introdus de tine)')
    expect(results).toHaveTextContent('Total1.400,00 lei')
  })

  it('rovinieta e amânată: nu apare în formular, iar cererea o dă drept valabilă (cost 0)', async () => {
    const requests = backend()
    savedPlan()
    const { user } = openPlanner()

    await openDetails(user)
    expect(screen.queryByText(/rovinietă/i)).not.toBeInTheDocument()
    expect(screen.queryByRole('combobox', { name: 'Norma de poluare' })).not.toBeInTheDocument()
    await calculate(user)

    await waitFor(() => expect(requests).toHaveLength(1))
    expect(requests[0]).toMatchObject({ hasValidVignette: true, emissionClass: 'euroVI' })
    const results = await screen.findByLabelText('Rezultatele planului')
    expect(results).not.toHaveTextContent(/rovinietă/i)
  })
})

describe('harta și rezultatele', () => {
  it('calcul reușit: distanța, porțiunile, carburantul, totalul și costul pe persoană', async () => {
    backend()
    savedPlan()
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    await calculate(user)

    const results = await screen.findByLabelText('Rezultatele planului')
    expect(results).toHaveTextContent('2.500 km')
    expect(results).toHaveTextContent('25 h')
    const legs = within(within(results).getByRole('list', { name: 'Porțiuni' })).getAllByRole('listitem')
    expect(legs.map((leg) => leg.textContent)).toEqual([
      'Arad → Deva150 km, 1 h 40 min',
      'Deva → Sibiu128 km, 1 h 30 min',
      'Sibiu → Arad2.222 km, 21 h 50 min',
    ])
    // Bulina fiecărei porțiuni: direcția în titlu și culoarea liniei ei de pe hartă, alta la fiecare porțiune.
    const dots = legs.map((leg) => leg.querySelector<HTMLElement>('[title]')!)
    expect(dots.map((dot) => dot.title)).toEqual(['Dus', 'Dus', 'Întors'])
    expect(dots.map((dot) => dot.style.background)).toEqual([0, 1, 2].map((i) => hexToRgb(legColor(i))))
    expect(results).toHaveTextContent('175 L')
    expect(results).toHaveTextContent('Între 1.260,00 lei și 1.382,50 lei')
    expect(within(results).getAllByText('1.312,50 lei')).toHaveLength(2)
    expect(results).toHaveTextContent('Pe persoană328,13 lei')
  })

  it('costul neîmpărțit (implicit): o singură persoană în cerere, fără cost pe persoană', async () => {
    const requests = backend()
    savedPlan({ splitCost: false })
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    expect(screen.getByText('Costul neîmpărțit')).toBeInTheDocument()
    await calculate(user)

    const results = await screen.findByLabelText('Rezultatele planului')
    expect(requests[0].people).toBe(1)
    expect(results).toHaveTextContent('Total1.312,50 lei')
    expect(results).not.toHaveTextContent('Pe persoană')
  })

  it('„Împart costul între persoane”: apare numărul de persoane, apoi costul pe persoană', async () => {
    backend()
    savedPlan({ splitCost: false })
    const { user } = openPlanner()

    await openDetails(user)
    expect(screen.queryByRole('textbox', { name: 'Persoane în mașină' })).not.toBeInTheDocument()
    await user.click(screen.getByRole('switch', { name: /Împart costul între persoane/ }))
    expect(screen.getByRole('textbox', { name: 'Persoane în mașină' })).toHaveValue('4')
    await calculate(user)

    const results = await screen.findByLabelText('Rezultatele planului')
    expect(results).toHaveTextContent('Pe persoană328,13 lei')
  })

  it('după calcul, costul se schimbă pe loc, fără cerere nouă și fără „Recalculează”', async () => {
    const requests = backend()
    savedPlan()
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    await calculate(user)
    const results = await screen.findByLabelText('Rezultatele planului')
    await openDetails(user)

    const consumption = screen.getByRole('textbox', { name: 'Consum mediu (L/100 km)' })
    await user.clear(consumption)
    expect(results).toHaveTextContent('Mai trebuie: consumul.')
    await user.type(consumption, '8')
    // 2.500 km × 8 L × 7,50 lei = 1.500,00 lei, împărțit la 4 = 375,00 lei.
    expect(results).toHaveTextContent('Total1.500,00 lei')
    expect(results).toHaveTextContent('Pe persoană375,00 lei')

    await user.click(screen.getByRole('switch', { name: /Împart costul între persoane/ }))
    expect(results).not.toHaveTextContent('Pe persoană')
    expect(requests).toHaveLength(1)
    expect(results).not.toHaveTextContent('Recalculează')
  })

  it('consumul orientativ e marcat ca estimare', async () => {
    backend()
    savedPlan({ knowsConsumption: false })
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    await calculate(user)

    const results = await screen.findByLabelText('Rezultatele planului')
    expect(results).toHaveTextContent('7 L/100 km (estimare)')
  })

  it('traseul schimbat după calcul: se reface singur, fără „Calculează”', async () => {
    const requests = backend()
    savedPlan()
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    await calculate(user)
    const results = await screen.findByLabelText('Rezultatele planului')
    await user.click(screen.getByRole('button', { name: 'Șterge oprirea 2' }))

    expect(within(results).getByRole('status')).toHaveTextContent('Se reface traseul…')
    await waitFor(() => expect(requests).toHaveLength(2), { timeout: 3000 })
    expect(requests[1].stops?.map((stop) => stop.name)).toEqual(['Deva'])
    await waitFor(() => expect(within(results).queryByRole('status')).not.toBeInTheDocument())
  })

  it('o oprire adăugată, dar încă aleasă: traseul vechi rămâne, fără cerere', async () => {
    const requests = backend()
    savedPlan()
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    await calculate(user)
    const results = await screen.findByLabelText('Rezultatele planului')
    await user.click(screen.getByRole('button', { name: 'Adaugă o oprire' }))

    expect(within(results).getByRole('status')).toHaveTextContent('Alege toate punctele ca să-l refac.')
    await new Promise((resolve) => setTimeout(resolve, 900))
    expect(requests).toHaveLength(1)
  })

  it('traseu imposibil: mesajul serverului, iar formularul rămâne completat', async () => {
    backend(() => problem(422, 'Traseul nu poate fi calculat: între puncte nu există drum cu mașina.', { type: 'RouteNotFound' }))
    savedPlan()
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    await calculate(user)

    expect(await screen.findByRole('alert')).toHaveTextContent('Traseul nu poate fi calculat')
    expect(screen.getByRole('combobox', { name: 'Plecare' })).toHaveValue('Arad')
  })

  it('limită de calcule depășită: spune peste câte minute', async () => {
    backend(() => problem(429, 'Prea multe calcule într-un timp scurt.', { retryAfterSeconds: 120 }, { 'Retry-After': '120' }))
    savedPlan()
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    await calculate(user)

    expect(await screen.findByRole('alert')).toHaveTextContent('Încearcă din nou peste 2 minute.')
  })

  it('preț lipsă (GPL fără preț mediu): traseul apare, plus propunerea de preț manual', async () => {
    backend()
    savedPlan({ fuelType: 'gpl' })
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    await calculate(user)

    const results = await screen.findByLabelText('Rezultatele planului')
    expect(results).toHaveTextContent('2.500 km')
    expect(results).toHaveTextContent('Lipsește prețul carburantului')
    expect(results).not.toHaveTextContent('Pe persoană')
    await user.click(within(results).getByRole('button', { name: 'Introdu prețul manual' }))
    expect(screen.getByRole('textbox', { name: 'Preț (lei/L)' })).toBeInTheDocument()
  })
})

describe('planul păstrat în browser', () => {
  it('revenire pe pagină: formularul are aceleași valori', async () => {
    backend()
    const { user, unmount } = openPlanner()
    await choosePlace(user, 'Plecare', 'Arad')
    await user.type(screen.getByRole('textbox', { name: 'Consum mediu (L/100 km)' }), '6,5')
    unmount()

    const again = openPlanner()

    expect(await screen.findByRole('combobox', { name: 'Plecare' })).toHaveValue('Arad')
    await openDetails(again.user)
    expect(screen.getByRole('textbox', { name: 'Consum mediu (L/100 km)' })).toHaveValue('6,5')
  })

  it('plan nou: formularul se golește, iar rezultatele dispar', async () => {
    backend()
    savedPlan()
    const { user } = openPlanner()

    await screen.findByDisplayValue('Sibiu')
    await calculate(user)
    await screen.findByLabelText('Rezultatele planului')
    await user.click(screen.getByRole('button', { name: 'Plan nou' }))

    expect(screen.getByRole('combobox', { name: 'Plecare' })).toHaveValue('')
    expect(screen.queryByRole('combobox', { name: 'Oprirea 1' })).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Rezultatele planului')).not.toBeInTheDocument()
    expect(JSON.parse(localStorage.getItem(PLAN_STORAGE_KEY)!)).toMatchObject({ start: null, stops: [] })
  })
})
