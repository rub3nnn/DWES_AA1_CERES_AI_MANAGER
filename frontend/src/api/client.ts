// Cliente HTTP mínimo sobre fetch. Convierte los ProblemDetails del backend
// en ApiError para que las pantallas muestren el mensaje tal cual.

export class ApiError extends Error {
  readonly status: number
  readonly title: string
  readonly fieldErrors: Record<string, string[]>
  readonly retryAfter: string | null

  constructor(status: number, title: string, detail: string | undefined,
              fieldErrors: Record<string, string[]>, retryAfter: string | null) {
    super(detail ?? title)
    this.status = status
    this.title = title
    this.fieldErrors = fieldErrors
    this.retryAfter = retryAfter
  }
}

type QueryValue = string | number | boolean | null | undefined

export function buildQuery(params?: object): string {
  if (!params) return ''
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params as Record<string, QueryValue>)) {
    if (value === undefined || value === null || value === '') continue
    search.set(key, String(value))
  }
  const text = search.toString()
  return text ? `?${text}` : ''
}

export interface RawResponse<T> {
  data: T
  headers: Headers
  status: number
}

export async function requestRaw<T>(method: string, url: string, body?: unknown,
                                    headers?: Record<string, string>): Promise<RawResponse<T>> {
  let response: Response
  try {
    response = await fetch(url, {
      method,
      headers: {
        Accept: 'application/json',
        ...(body !== undefined ? { 'Content-Type': 'application/json' } : {}),
        ...headers,
      },
      body: body !== undefined ? JSON.stringify(body) : undefined,
    })
  } catch {
    throw new ApiError(0, 'Sin conexión', 'No se ha podido contactar con la API. ¿Está arrancado el backend?', {}, null)
  }

  const text = await response.text()
  const json = text ? safeParse(text) : undefined

  if (!response.ok) {
    const problem = (json ?? {}) as { title?: string; detail?: string; errors?: Record<string, string[]> }
    throw new ApiError(
      response.status,
      problem.title ?? `Error ${response.status}`,
      problem.detail,
      problem.errors ?? {},
      response.headers.get('Retry-After'),
    )
  }

  return { data: json as T, headers: response.headers, status: response.status }
}

export async function request<T>(method: string, url: string, body?: unknown): Promise<T> {
  return (await requestRaw<T>(method, url, body)).data
}

function safeParse(text: string): unknown {
  try {
    return JSON.parse(text)
  } catch {
    return { title: text }
  }
}
