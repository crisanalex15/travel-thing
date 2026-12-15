// Erorile de la server, pregătite pentru formulare (design, decizia 9).

export interface ProblemLike {
  title?: string | null
  detail?: string | null
  errors?: Record<string, string[]>
}

export interface FormProblem {
  /** Mesajul de deasupra formularului; null când toate erorile țin de câmpuri. */
  message: string | null
  /** Prima eroare pentru fiecare câmp al formularului. */
  fieldErrors: Record<string, string>
  status: number
}

const GENERIC = 'A apărut o problemă. Încearcă din nou.'

/** „Password”, „$.password” sau „password” → „password”. */
function normalizeField(key: string) {
  const name = key.replace(/^\$\./, '')
  return name.charAt(0).toLowerCase() + name.slice(1)
}

function minutes(count: number) {
  if (count === 1) return '1 minut'
  const rest = count % 100
  return rest === 0 || rest >= 20 ? `${count} de minute` : `${count} minute`
}

/** Minutele de așteptare din `Retry-After` (secunde), rotunjite în sus. */
export function retryAfterMinutes(response: Response): number | null {
  const seconds = Number(response.headers.get('Retry-After'))
  return Number.isFinite(seconds) && seconds > 0 ? Math.ceil(seconds / 60) : null
}

/**
 * Transformă un răspuns de eroare în erori de câmp și un mesaj general.
 * `fields` sunt câmpurile formularului; `rename` mută cheile serverului pe alte câmpuri (de exemplu newPassword → password).
 * O eroare pe un câmp care nu e în formular ajunge în mesajul general.
 */
export function toFormProblem(
  error: unknown,
  response: Response,
  fields: readonly string[] = [],
  rename: Record<string, string> = {},
): FormProblem {
  const problem = (typeof error === 'object' && error !== null ? error : {}) as ProblemLike
  const fieldErrors: Record<string, string> = {}
  const unplaced: string[] = []

  for (const [key, messages] of Object.entries(problem.errors ?? {})) {
    const normalized = normalizeField(key)
    const field = rename[normalized] ?? normalized
    const first = messages[0]
    if (!first) continue
    if (fields.includes(field)) {
      fieldErrors[field] ??= first
    } else {
      unplaced.push(first)
    }
  }

  let message: string | null
  if (response.status === 429) {
    const wait = retryAfterMinutes(response)
    const title = problem.title ?? 'Prea multe încercări.'
    message = wait ? `${title} Încearcă din nou peste ${minutes(wait)}.` : `${title} Încearcă din nou mai târziu.`
  } else if (unplaced.length > 0) {
    message = unplaced.join(' ')
  } else if (Object.keys(fieldErrors).length > 0) {
    message = null
  } else {
    message = [problem.title, problem.detail].filter(Boolean).join(' ') || GENERIC
  }

  return { message, fieldErrors, status: response.status }
}

/** Pentru erori de rețea (serverul nu răspunde). */
export const NETWORK_PROBLEM: FormProblem = {
  message: 'Serverul nu răspunde. Verifică conexiunea și încearcă din nou.',
  fieldErrors: {},
  status: 0,
}

function isFormProblem(value: unknown): value is FormProblem {
  return typeof value === 'object' && value !== null && 'fieldErrors' in value && 'status' in value
}

/** Eroarea unei mutații, ca FormProblem (orice altceva decât un răspuns al serverului e o eroare de rețea). */
export function problemOf(error: unknown): FormProblem {
  return isFormProblem(error) ? error : NETWORK_PROBLEM
}

/**
 * Așteaptă un apel `api.*` și aruncă un FormProblem dacă răspunsul nu e de succes.
 * Folosit în `mutationFn`, ca eroarea mutației să fie mereu un FormProblem.
 */
export async function expectOk<T>(
  call: Promise<{ data?: T; error?: unknown; response: Response }>,
  fields: readonly string[] = [],
  rename: Record<string, string> = {},
): Promise<T | undefined> {
  let result: Awaited<typeof call>
  try {
    result = await call
  } catch {
    throw NETWORK_PROBLEM
  }
  if (!result.response.ok) {
    throw toFormProblem(result.error, result.response, fields, rename)
  }
  return result.data
}
