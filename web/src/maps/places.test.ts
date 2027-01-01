import { describe, expect, it } from 'vitest'
import { pointAt, type PlaceSearch } from './places'

function searchThatNames(name: string | null | Error): PlaceSearch {
  return {
    suggest: async () => [],
    resolve: async () => {
      throw new Error('nefolosit')
    },
    describe: async () => {
      if (name instanceof Error) throw name
      return name
    },
  }
}

describe('punctul ales pe hartă', () => {
  it('primește numele dat de Google', async () => {
    expect(await pointAt(searchThatNames('Sibiu'), 45.7983, 24.1256)).toEqual({ name: 'Sibiu', lat: 45.7983, lng: 24.1256 })
  })

  it.each([
    ['Google nu știe locul', null],
    ['geocodarea nu merge', new Error('REQUEST_DENIED')],
  ])('%s: numele e din coordonate', async (_, name) => {
    const point = await pointAt(searchThatNames(name), 45.79832, 24.12561)

    expect(point.name).toBe('Punct pe hartă (45,7983; 24,1256)')
    expect(point).toMatchObject({ lat: 45.79832, lng: 24.12561 })
  })

  it('fără căutare: tot coordonatele', async () => {
    expect((await pointAt(null, 46.1866, 21.3123)).name).toBe('Punct pe hartă (46,1866; 21,3123)')
  })
})
