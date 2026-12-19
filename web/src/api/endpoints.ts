import { apiFetch, apiRequest } from './client'
import type {
  Game,
  LeaderboardRow,
  Player,
  PlayerProfile,
  ReportOutcome,
  Tokens,
  Tournament,
  TournamentSummary,
} from './types'

// One function per API endpoint, so pages never build URLs themselves

// ---------- Accounts ----------
export const login = (email: string, password: string) =>
  apiFetch<Tokens>('POST', '/api/auth/login', { email, password })

export const register = (email: string, password: string, gamerTag: string) =>
  apiFetch<Tokens>('POST', '/api/auth/register', { email, password, gamerTag })

export const getMe = () => apiFetch<Player>('GET', '/api/players/me')

// ---------- Games and players ----------
export const getGames = () => apiFetch<Game[]>('GET', '/api/games')

export const getLeaderboard = (gameId: number) =>
  apiFetch<LeaderboardRow[]>('GET', `/api/games/${gameId}/leaderboard`)

export const getPlayer = (id: number) => apiFetch<PlayerProfile>('GET', `/api/players/${id}`)

// ---------- Tournaments ----------
export const getTournaments = () => apiFetch<TournamentSummary[]>('GET', '/api/tournaments')

export const getTournament = (id: number) => apiFetch<Tournament>('GET', `/api/tournaments/${id}`)

export interface NewTournament {
  name: string
  gameId: number
  startsAt: string
  maxPlayers: number
}

export const createTournament = (tournament: NewTournament) =>
  apiFetch<Tournament>('POST', '/api/tournaments', tournament)

export const joinTournament = (joinCode: string) =>
  apiFetch<Tournament>('POST', '/api/tournaments/join', { joinCode })

export const startTournament = (id: number) =>
  apiFetch<Tournament>('POST', `/api/tournaments/${id}/start`)

export const removeEntry = (tournamentId: number, entryId: number) =>
  apiFetch<void>('DELETE', `/api/tournaments/${tournamentId}/entries/${entryId}`)

// ---------- Results ----------
// 200 = recorded, 202 = waiting for the opponent, 409 = the players disagree
export async function reportResult(matchId: number, scoreOne: number, scoreTwo: number) {
  const { status, body } = await apiRequest<Tournament>('POST', `/api/matches/${matchId}/result`, { scoreOne, scoreTwo })
  const outcome: ReportOutcome = status === 202 ? 'awaitingOpponent' : status === 409 ? 'disputed' : 'recorded'
  return { outcome, tournament: body }
}

export const correctResult = (matchId: number, scoreOne: number, scoreTwo: number) =>
  apiFetch<Tournament>('PUT', `/api/matches/${matchId}/result`, { scoreOne, scoreTwo })
