import type { Tokens } from './types'

// Every call to the API goes through apiFetch. It adds the bearer token, swaps an
// expired token for a new one once, and turns error responses into an ApiError
// carrying the API's ProblemDetails message.

const baseUrl = import.meta.env.VITE_API_BASE_URL ?? ''
const storageKey = 'bracketnight.tokens'

export class ApiError extends Error {
  readonly status: number
  readonly body: unknown

  constructor(status: number, message: string, body: unknown) {
    super(message)
    this.status = status
    this.body = body
  }
}

// ---------- Tokens, kept in localStorage so a refresh doesn't sign you out ----------

type SignedOutListener = () => void
const signedOutListeners = new Set<SignedOutListener>()

export function getTokens(): Tokens | null {
  const saved = localStorage.getItem(storageKey)
  return saved ? (JSON.parse(saved) as Tokens) : null
}

export function saveTokens(tokens: Tokens) {
  localStorage.setItem(storageKey, JSON.stringify(tokens))
}

export function clearTokens() {
  localStorage.removeItem(storageKey)
}

// Lets the auth context hear when a session can't be refreshed
export function onSignedOut(listener: SignedOutListener) {
  signedOutListeners.add(listener)
  return () => {
    signedOutListeners.delete(listener)
  }
}

// ---------- Requests ----------

export interface ApiResponse<T> {
  status: number
  body: T
}

export async function apiRequest<T>(method: string, path: string, body?: unknown): Promise<ApiResponse<T>> {
  let response = await send(method, path, body)

  // The access token lasts an hour. On a 401, try the refresh token once.
  if (response.status === 401 && getTokens() && path !== '/api/auth/refresh') {
    if (await refreshTokens()) {
      response = await send(method, path, body)
    } else {
      clearTokens()
      signedOutListeners.forEach((listener) => listener())
    }
  }

  const data = await readBody(response)
  if (!response.ok && !isTournamentConflict(response.status, data)) {
    throw new ApiError(response.status, errorMessage(response.status, data), data)
  }

  return { status: response.status, body: data as T }
}

// Most callers only want the body
export async function apiFetch<T>(method: string, path: string, body?: unknown): Promise<T> {
  return (await apiRequest<T>(method, path, body)).body
}

function send(method: string, path: string, body?: unknown) {
  const headers: Record<string, string> = { Accept: 'application/json' }
  const tokens = getTokens()
  if (tokens) headers.Authorization = `Bearer ${tokens.accessToken}`
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  return fetch(baseUrl + path, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  })
}

async function refreshTokens(): Promise<boolean> {
  const tokens = getTokens()
  if (!tokens) return false

  const response = await fetch(`${baseUrl}/api/auth/refresh`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ refreshToken: tokens.refreshToken }),
  })
  if (!response.ok) return false

  saveTokens((await response.json()) as Tokens)
  return true
}

async function readBody(response: Response): Promise<unknown> {
  const text = await response.text()
  if (!text) return null
  try {
    return JSON.parse(text)
  } catch {
    return text
  }
}

// A disputed score comes back as 409 with the tournament as the body, not an error
function isTournamentConflict(status: number, data: unknown) {
  return status === 409 && typeof data === 'object' && data !== null && 'rounds' in data
}

// ProblemDetails puts the readable message in "detail"
function errorMessage(status: number, data: unknown): string {
  if (typeof data === 'object' && data !== null) {
    const problem = data as { detail?: string; title?: string }
    if (problem.detail) return problem.detail
    if (problem.title) return problem.title
  }
  if (status === 401) return 'Sign in to do that.'
  if (status === 403) return "You're not allowed to do that."
  return `Something went wrong (${status}). Try again.`
}
