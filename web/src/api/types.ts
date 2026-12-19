// The shapes the API sends and receives. They match the C# records in BracketNight.Api/Dtos.

export type TournamentStatus = 'Open' | 'InProgress' | 'Finished'
export type MatchStatus = 'Waiting' | 'Ready' | 'Finished'

export interface Tokens {
  accessToken: string
  refreshToken: string
  expiresIn: number
}

export interface Game {
  id: number
  name: string
}

export interface Player {
  id: number
  gamerTag: string
}

export interface TournamentSummary {
  id: number
  gameId: number
  gameName: string
  name: string
  startsAt: string
  format: string
  maxPlayers: number
  playerCount: number
  status: TournamentStatus
}

export interface Entry {
  id: number
  playerId: number
  gamerTag: string
  seed: number | null
}

export interface MatchPlayer {
  entryId: number
  playerId: number
  gamerTag: string
  seed: number | null
}

export interface Match {
  id: number
  round: number
  position: number
  playerOne: MatchPlayer | null
  playerTwo: MatchPlayer | null
  scoreOne: number | null
  scoreTwo: number | null
  winnerEntryId: number | null
  nextMatchId: number | null
  isBye: boolean
  status: MatchStatus
  playerOneRatingChange: number | null
  playerTwoRatingChange: number | null
  claimedScoreOne: number | null
  claimedScoreTwo: number | null
  claimedByEntryId: number | null
  isDisputed: boolean
}

export interface Round {
  round: number
  name: string
  matches: Match[]
}

export interface Tournament {
  id: number
  gameId: number
  gameName: string
  name: string
  startsAt: string
  format: string
  maxPlayers: number
  joinCode: string | null
  status: TournamentStatus
  isOrganiser: boolean
  myEntryId: number | null
  entries: Entry[]
  rounds: Round[]
}

export interface LeaderboardRow {
  rank: number
  playerId: number
  gamerTag: string
  rating: number
  matchesPlayed: number
  wins: number
  losses: number
}

export interface PlayerGameRating {
  gameId: number
  gameName: string
  rating: number
  matchesPlayed: number
  wins: number
  losses: number
}

export interface RecentMatch {
  matchId: number
  tournamentId: number
  tournamentName: string
  gameName: string
  round: number
  opponentPlayerId: number
  opponentGamerTag: string
  scoreFor: number
  scoreAgainst: number
  won: boolean
  ratingChange: number | null
  finishedAt: string
}

export interface PlayerProfile {
  id: number
  gamerTag: string
  ratings: PlayerGameRating[]
  tournamentsPlayed: number
  tournamentsWon: number
  matchesWon: number
  matchesLost: number
  recentMatches: RecentMatch[]
}

// What reporting a score did. See MatchesController.Report.
export type ReportOutcome = 'recorded' | 'awaitingOpponent' | 'disputed'
