import type { Match, Tournament } from '../api/types'

// What the signed-in user can do with a match. Mirrors the API's rules, so the
// page only shows buttons that will work. The API still checks everything.
export type MatchAction = 'report' | 'correct' | null

export function matchAction(tournament: Tournament, match: Match): MatchAction {
  if (match.isBye || !match.playerOne || !match.playerTwo) return null

  if (tournament.isOrganiser) {
    if (match.status === 'Ready') return 'report'
    if (match.status === 'Finished') return 'correct'
    return null
  }

  const myEntry = tournament.myEntryId
  const isPlaying = myEntry !== null && (match.playerOne.entryId === myEntry || match.playerTwo.entryId === myEntry)
  return isPlaying && match.status === 'Ready' ? 'report' : null
}

// A line under the match saying where a reported score stands
export function claimStatus(match: Match): string | null {
  if (match.status !== 'Ready' || match.claimedByEntryId === null) return null

  const claimer = [match.playerOne, match.playerTwo].find((p) => p?.entryId === match.claimedByEntryId)
  const score = `${match.claimedScoreOne}–${match.claimedScoreTwo}`
  return match.isDisputed
    ? `Disputed: the players sent different scores. The organiser decides.`
    : `${claimer?.gamerTag ?? 'A player'} reported ${score}. Waiting for their opponent to confirm.`
}
