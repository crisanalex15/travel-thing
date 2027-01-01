import { describe, expect, it } from 'vitest'
import { hasReturnLeg, isRoundTrip, legColor, legDirections, LEG_PALETTE, routePaths } from './routeLegs'

const ARAD = { name: 'Arad', lat: 46.1866, lng: 21.3123 }
const DEVA = { name: 'Deva', lat: 45.8667, lng: 22.9 }
const SIBIU = { name: 'Sibiu', lat: 45.7983, lng: 24.1256 }

const ROUND_TRIP = {
  polyline: 'tot',
  legs: [{ polyline: 'arad-deva' }, { polyline: 'deva-sibiu' }, { polyline: 'sibiu-arad' }],
}

describe('porțiunile dus și întors', () => {
  it('dus-întors: sosirea e chiar plecarea', () => {
    expect(isRoundTrip([ARAD, DEVA, SIBIU, ARAD])).toBe(true)
    expect(isRoundTrip([ARAD, DEVA, SIBIU])).toBe(false)
    expect(isRoundTrip([ARAD])).toBe(false)
  })

  it('la dus-întors, ultima porțiune e întorsul; restul sunt dus', () => {
    expect(legDirections(3, true)).toEqual(['dus', 'dus', 'intors'])
    expect(legDirections(2, false)).toEqual(['dus', 'dus'])
    expect(legDirections(1, true)).toEqual(['dus'])
  })

  it('comutatorul apare doar când există și dus, și întors', () => {
    expect(hasReturnLeg(3, true)).toBe(true)
    expect(hasReturnLeg(1, true)).toBe(false)
    expect(hasReturnLeg(3, false)).toBe(false)
  })

  it('Traseul arată toate porțiunile, fiecare cu direcția și culoarea ei', () => {
    expect(routePaths(ROUND_TRIP, true, 'traseul')).toEqual([
      { polyline: 'arad-deva', direction: 'dus', color: legColor(0) },
      { polyline: 'deva-sibiu', direction: 'dus', color: legColor(1) },
      { polyline: 'sibiu-arad', direction: 'intors', color: legColor(2) },
    ])
  })

  it('porțiunile vecine au culori diferite, iar culorile se reiau după paletă', () => {
    expect(new Set([0, 1, 2, 3].map(legColor)).size).toBe(4)
    expect(legColor(LEG_PALETTE.length)).toBe(legColor(0))
  })

  it('o porțiune își păstrează culoarea și când harta arată doar întorsul', () => {
    expect(routePaths(ROUND_TRIP, true, 'intors')[0].color).toBe(legColor(2))
  })

  it('Dus și Întors arată doar porțiunile lor', () => {
    expect(routePaths(ROUND_TRIP, true, 'dus').map((p) => p.polyline)).toEqual(['arad-deva', 'deva-sibiu'])
    expect(routePaths(ROUND_TRIP, true, 'intors').map((p) => p.polyline)).toEqual(['sibiu-arad'])
  })

  it('fără linia unei porțiuni, se desenează tot traseul dintr-o bucată', () => {
    const route = { polyline: 'tot', legs: [{ polyline: 'a' }, { polyline: '' }] }
    expect(routePaths(route, true, 'traseul')).toEqual([{ polyline: 'tot', direction: 'dus', color: legColor(0) }])
    expect(routePaths({ polyline: '', legs: [] }, false, 'traseul')).toEqual([])
  })
})
