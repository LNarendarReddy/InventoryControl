export class ApiError extends Error {
  readonly status: number
  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

async function send(path: string, init: RequestInit = {}): Promise<Response> {
  let response: Response
  try {
    response = await fetch(`/api${path}`, init)
  } catch (error) {
    if (init.signal?.aborted) throw error
    throw new ApiError(0, 'Cannot reach the server. Check the connection and try again.')
  }
  if (response.ok) return response
  const body = await response.json().catch(() => null)
  if (response.status === 401 && !path.startsWith('/auth/')) window.dispatchEvent(new Event('session-ended'))
  throw new ApiError(response.status, body?.message ?? (response.status >= 500
    ? 'The server did not answer. Try again in a moment.' : `The request failed (${response.status}).`))
}

export async function getJson<T>(path: string, signal?: AbortSignal): Promise<T> {
  return (await send(path, { signal })).json()
}

export const post = (path: string, body: unknown = {}, signal?: AbortSignal) => change('POST', path, body, signal)

export function change(method: 'POST' | 'PUT' | 'DELETE', path: string, body: unknown = {}, signal?: AbortSignal): Promise<Response> {
  return send(path, {
    method,
    headers: { 'Content-Type': 'application/json', 'X-NSRetail': 'web' },
    body: JSON.stringify(body),
    signal,
  })
}

export const messageOf = (error: unknown) => (error instanceof Error ? error.message : 'Something went wrong.')
