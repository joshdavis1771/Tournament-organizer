import type { Match, MatchPlayer, Tournament } from '../api/types'

// Builders for test data, so each test only spells out what it cares about

export const player = (entryId: number, gamerTag: string, seed = entryId): MatchPlayer => ({
  entryId,
  playerId: entryId * 10,
  gamerTag,
  seed,
})

export const match = (overrides: Partial<Match> = {}): Match => ({
  id: 1,
  round: 1,
  position: 1,
  playerOne: player(1, 'Alex'),
  playerTwo: player(2, 'Sam'),
  scoreOne: null,
  scoreTwo: null,
  winnerEntryId: null,
  nextMatchId: null,
  isBye: false,
  status: 'Ready',
  playerOneRatingChange: null,
  playerTwoRatingChange: null,
  claimedScoreOne: null,
  claimedScoreTwo: null,
  claimedByEntryId: null,
  isDisputed: false,
  ...overrides,
})

export const tournament = (overrides: Partial<Tournament> = {}): Tournament => ({
  id: 1,
  gameId: 1,
  gameName: 'Street Fighter 6',
  name: 'Friday Night Fights',
  startsAt: '2026-12-18T19:00:00Z',
  format: 'SingleElimination',
  maxPlayers: 8,
  joinCode: null,
  status: 'InProgress',
  isOrganiser: false,
  myEntryId: null,
  entries: [],
  rounds: [],
  ...overrides,
})
