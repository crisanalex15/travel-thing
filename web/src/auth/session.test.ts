import { delay, http, HttpResponse } from 'msw'
import { describe, expect, it, vi } from 'vitest'
import { server, sessionBody, sessionEnded } from '../test/server'
import { endSession, getAccessToken, getStatus, refreshOnce, startSession } from './session'

function countRefreshes(respond: () => Response | Promise<Response>) {
  const calls = { count: 0 }
  server.use(
    http.post('/auth/refresh', async () => {
      calls.count++
      await delay(20)
      return respond()
    }),
  )
  return calls
}

describe('sesiunea', () => {
  it('pornește în starea „loading”, fără token', () => {
    expect(getStatus()).toBe('loading')
    expect(getAccessToken()).toBeNull()
  })

  it('reînnoirile simultane fac un singur POST /auth/refresh', async () => {
    const calls = countRefreshes(() => HttpResponse.json(sessionBody('nou')))

    const results = await Promise.all([refreshOnce(), refreshOnce(), refreshOnce()])

    expect(results).toEqual([true, true, true])
    expect(calls.count).toBe(1)
    expect(getStatus()).toBe('authenticated')
    expect(getAccessToken()).toBe('nou')
  })

  it('după ce reînnoirea s-a terminat, următoarea pornește o cerere nouă', async () => {
    const calls = countRefreshes(() => HttpResponse.json(sessionBody()))

    await refreshOnce()
    await refreshOnce()

    expect(calls.count).toBe(2)
  })

  it('o reînnoire refuzată trece sesiunea în „anonymous”', async () => {
    startSession('vechi')
    countRefreshes(sessionEnded)

    expect(await refreshOnce()).toBe(false)
    expect(getStatus()).toBe('anonymous')
    expect(getAccessToken()).toBeNull()
  })

  it('serverul indisponibil e tratat ca sesiune încheiată', async () => {
    server.use(http.post('/auth/refresh', () => HttpResponse.error()))

    expect(await refreshOnce()).toBe(false)
    expect(getStatus()).toBe('anonymous')
  })

  it('fără navigator.locks (ca în jsdom), reînnoirea merge doar cu serializarea din tab', async () => {
    expect('locks' in navigator).toBe(false)
    const calls = countRefreshes(() => HttpResponse.json(sessionBody()))

    await Promise.all([refreshOnce(), refreshOnce()])

    expect(calls.count).toBe(1)
  })

  it('cu navigator.locks, reînnoirea rulează sub lacătul „itinerar-refresh”', async () => {
    const request = vi.fn((_name: string, run: () => Promise<boolean>) => run())
    vi.stubGlobal('navigator', { ...navigator, locks: { request } })
    countRefreshes(() => HttpResponse.json(sessionBody()))

    expect(await refreshOnce()).toBe(true)
    expect(request).toHaveBeenCalledTimes(1)
    expect(request.mock.calls[0]?.[0]).toBe('itinerar-refresh')
  })

  it('nu salvează nimic în localStorage, sessionStorage sau cookie-uri accesibile scripturilor', async () => {
    const setItem = vi.spyOn(Storage.prototype, 'setItem')
    countRefreshes(() => HttpResponse.json(sessionBody('secret')))

    startSession('primul')
    await refreshOnce()
    endSession()

    expect(setItem).not.toHaveBeenCalled()
    expect(localStorage.length).toBe(0)
    expect(sessionStorage.length).toBe(0)
    expect(document.cookie).not.toContain('secret')
  })
})
