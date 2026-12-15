import { describe, expect, it } from 'vitest'
import { expectOk, NETWORK_PROBLEM, problemOf, toFormProblem } from './problems'

const response = (status: number, headers?: HeadersInit) => new Response(null, { status, headers })

describe('toFormProblem', () => {
  it('ValidationProblemDetails: erorile ajung pe câmpurile formularului, oricum ar fi scrise cheile', () => {
    const problem = toFormProblem(
      {
        title: 'One or more validation errors occurred.',
        errors: {
          Password: ['Parola trebuie să aibă cel puțin 10 caractere.', 'A doua eroare'],
          '$.email': ['Adresa de email nu este validă.'],
        },
      },
      response(400),
      ['email', 'password'],
    )

    expect(problem.fieldErrors).toEqual({
      password: 'Parola trebuie să aibă cel puțin 10 caractere.',
      email: 'Adresa de email nu este validă.',
    })
    expect(problem.message).toBeNull()
    expect(problem.status).toBe(400)
  })

  it('cheile serverului se pot muta pe alt câmp', () => {
    const problem = toFormProblem({ errors: { newPassword: ['Prea scurtă.'] } }, response(400), ['password'], {
      newPassword: 'password',
    })

    expect(problem.fieldErrors).toEqual({ password: 'Prea scurtă.' })
  })

  it('o eroare pe un câmp care nu e în formular devine mesaj general', () => {
    const problem = toFormProblem({ errors: { userId: ['Id invalid.'] } }, response(400), ['password'])

    expect(problem.fieldErrors).toEqual({})
    expect(problem.message).toBe('Id invalid.')
  })

  it('ProblemDetails: mesajul vine din title și detail', () => {
    const problem = toFormProblem(
      { title: 'Emailul nu este confirmat.', detail: 'Deschide linkul din emailul de confirmare.' },
      response(403),
    )

    expect(problem.message).toBe('Emailul nu este confirmat. Deschide linkul din emailul de confirmare.')
    expect(problem.status).toBe(403)
  })

  it('un răspuns fără corp primește un mesaj generic', () => {
    expect(toFormProblem(undefined, response(500)).message).toBe('A apărut o problemă. Încearcă din nou.')
  })

  it.each([
    ['1', '1 minut'],
    ['60', '1 minut'],
    ['61', '2 minute'],
    ['899', '15 minute'],
    ['1200', '20 de minute'],
  ])('429 cu Retry-After: %s secunde → %s', (seconds, text) => {
    const problem = toFormProblem({ title: 'Prea multe încercări eșuate.' }, response(429, { 'Retry-After': seconds }))

    expect(problem.message).toBe(`Prea multe încercări eșuate. Încearcă din nou peste ${text}.`)
  })

  it('429 fără Retry-After', () => {
    expect(toFormProblem({ title: 'Prea multe încercări.' }, response(429)).message).toBe(
      'Prea multe încercări. Încearcă din nou mai târziu.',
    )
  })
})

describe('expectOk și problemOf', () => {
  it('întoarce datele unui răspuns de succes', async () => {
    await expect(expectOk(Promise.resolve({ data: 42, response: response(200) }))).resolves.toBe(42)
  })

  it('aruncă un FormProblem pentru un răspuns de eroare', async () => {
    const error = await expectOk(Promise.resolve({ error: { title: 'Nu.' }, response: response(401) })).catch((e) => e)

    expect(problemOf(error)).toMatchObject({ message: 'Nu.', status: 401 })
  })

  it('o eroare de rețea devine NETWORK_PROBLEM', async () => {
    const error = await expectOk(Promise.reject(new TypeError('Failed to fetch'))).catch((e) => e)

    expect(problemOf(error)).toBe(NETWORK_PROBLEM)
    expect(problemOf(new Error('altceva'))).toBe(NETWORK_PROBLEM)
  })
})
