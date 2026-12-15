import { delay, http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { getStatus, startSession } from '../auth/session'
import { me, server, sessionBody, sessionEnded } from '../test/server'
import { api } from './client'

/** /auth/me acceptă doar token-ul `valid`; /auth/refresh dă token-ul `valid`. */
function backendWithExpiredToken() {
  const calls = { refresh: 0, me: 0 }
  server.use(
    http.post('/auth/refresh', async () => {
      calls.refresh++
      await delay(20)
      return HttpResponse.json(sessionBody('valid'))
    }),
    http.get('/auth/me', ({ request }) => {
      calls.me++
      return request.headers.get('Authorization') === 'Bearer valid'
        ? HttpResponse.json(me)
        : new HttpResponse(null, { status: 401 })
    }),
  )
  return calls
}

describe('clientul API', () => {
  it('trimite token-ul de acces la /auth/me', async () => {
    startSession('valid')
    backendWithExpiredToken()

    const { data } = await api.GET('/auth/me')

    expect(data).toEqual(me)
  })

  it('nu trimite token-ul la rutele publice /auth/*', async () => {
    startSession('valid')
    let authorization: string | null = 'necitit'
    server.use(
      http.post('/auth/login', ({ request }) => {
        authorization = request.headers.get('Authorization')
        return HttpResponse.json(sessionBody())
      }),
    )

    await api.POST('/auth/login', { body: { email: 'a@b.ro', password: 'x', clientType: 'web' } })

    expect(authorization).toBeNull()
  })

  it('token expirat: reînnoiește sesiunea și repetă cererea', async () => {
    startSession('expirat')
    const calls = backendWithExpiredToken()

    const { data, response } = await api.GET('/auth/me')

    expect(response.status).toBe(200)
    expect(data).toEqual(me)
    expect(calls.refresh).toBe(1)
    expect(calls.me).toBe(2)
  })

  it('trei cereri respinse simultan: o singură reînnoire, toate repetate cu noul token', async () => {
    startSession('expirat')
    const calls = backendWithExpiredToken()

    const results = await Promise.all([api.GET('/auth/me'), api.GET('/auth/me'), api.GET('/auth/me')])

    expect(results.map((r) => r.response.status)).toEqual([200, 200, 200])
    expect(calls.refresh).toBe(1)
    expect(calls.me).toBe(6)
  })

  it('repetă și cererile cu corp (POST), după reînnoire', async () => {
    startSession('expirat')
    backendWithExpiredToken()
    let calls = 0
    server.use(
      http.post('/auth/logout-all', ({ request }) => {
        calls++
        return request.headers.get('Authorization') === 'Bearer valid'
          ? new HttpResponse(null, { status: 204 })
          : new HttpResponse(null, { status: 401 })
      }),
    )

    const { response } = await api.POST('/auth/logout-all')

    expect(response.status).toBe(204)
    expect(calls).toBe(2)
  })

  it('reînnoire refuzată: persoana devine neautentificată, iar cererea rămâne respinsă', async () => {
    startSession('expirat')
    server.use(
      http.post('/auth/refresh', sessionEnded),
      http.get('/auth/me', () => new HttpResponse(null, { status: 401 })),
    )

    const { response } = await api.GET('/auth/me')

    expect(response.status).toBe(401)
    expect(getStatus()).toBe('anonymous')
  })
})
