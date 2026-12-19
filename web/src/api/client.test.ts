import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, apiFetch, getTokens, saveTokens } from './client'

const json = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

afterEach(() => vi.unstubAllGlobals())

describe('apiFetch', () => {
  it('sends the saved access token', async () => {
    saveTokens({ accessToken: 'abc', refreshToken: 'r', expiresIn: 3600 })
    const fetchMock = vi.fn().mockResolvedValue(json(200, []))
    vi.stubGlobal('fetch', fetchMock)

    await apiFetch('GET', '/api/games')

    expect(fetchMock.mock.calls[0][1].headers.Authorization).toBe('Bearer abc')
  })

  it('throws an ApiError with the ProblemDetails message', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(json(409, { title: 'Conflict', detail: 'This tournament is full.' })))

    const error = await apiFetch('POST', '/api/tournaments/join', { joinCode: 'ABC123' }).catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 409, message: 'This tournament is full.' })
  })

  it('refreshes an expired token once and retries', async () => {
    saveTokens({ accessToken: 'old', refreshToken: 'refresh-me', expiresIn: 3600 })
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(json(200, { accessToken: 'new', refreshToken: 'r2', expiresIn: 3600 }))
      .mockResolvedValueOnce(json(200, { id: 1, gamerTag: 'Sam' }))
    vi.stubGlobal('fetch', fetchMock)

    const me = await apiFetch('GET', '/api/players/me')

    expect(me).toEqual({ id: 1, gamerTag: 'Sam' })
    expect(fetchMock.mock.calls[1][0]).toBe('/api/auth/refresh')
    expect(fetchMock.mock.calls[2][1].headers.Authorization).toBe('Bearer new')
    expect(getTokens()?.accessToken).toBe('new')
  })

  it('signs out when the refresh token has expired too', async () => {
    saveTokens({ accessToken: 'old', refreshToken: 'expired', expiresIn: 3600 })
    vi.stubGlobal('fetch', vi.fn()
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(new Response(null, { status: 401 })))

    await expect(apiFetch('GET', '/api/players/me')).rejects.toMatchObject({ status: 401 })
    expect(getTokens()).toBeNull()
  })

  it('returns a disputed score (409 with a tournament) instead of throwing', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(json(409, { id: 1, rounds: [] })))

    await expect(apiFetch('POST', '/api/matches/1/result', { scoreOne: 2, scoreTwo: 1 })).resolves.toEqual({ id: 1, rounds: [] })
  })
})
