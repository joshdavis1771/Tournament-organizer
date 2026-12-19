import { describe, expect, it } from 'vitest'
import { match, tournament } from '../test/fixtures'
import { claimStatus, matchAction } from './matchRules'

describe('matchAction', () => {
  it('lets the organiser report a ready match', () => {
    expect(matchAction(tournament({ isOrganiser: true }), match())).toBe('report')
  })

  it('lets the organiser correct a finished match', () => {
    expect(matchAction(tournament({ isOrganiser: true }), match({ status: 'Finished', winnerEntryId: 1 }))).toBe('correct')
  })

  it('lets a player report their own match', () => {
    expect(matchAction(tournament({ myEntryId: 2 }), match())).toBe('report')
  })

  it("doesn't let a player report someone else's match", () => {
    expect(matchAction(tournament({ myEntryId: 3 }), match())).toBeNull()
  })

  it("doesn't let a player correct a finished match", () => {
    expect(matchAction(tournament({ myEntryId: 1 }), match({ status: 'Finished', winnerEntryId: 1 }))).toBeNull()
  })

  it('offers nothing for a bye or a match still waiting for players', () => {
    const organiser = tournament({ isOrganiser: true })
    expect(matchAction(organiser, match({ isBye: true, playerTwo: null, status: 'Finished' }))).toBeNull()
    expect(matchAction(organiser, match({ playerTwo: null, status: 'Waiting' }))).toBeNull()
  })
})

describe('claimStatus', () => {
  it('says who reported a score and that it needs confirming', () => {
    const claimed = match({ claimedScoreOne: 2, claimedScoreTwo: 1, claimedByEntryId: 1 })
    expect(claimStatus(claimed)).toBe('Alex reported 2–1. Waiting for their opponent to confirm.')
  })

  it('flags a dispute', () => {
    const disputed = match({ claimedScoreOne: 2, claimedScoreTwo: 1, claimedByEntryId: 1, isDisputed: true })
    expect(claimStatus(disputed)).toMatch(/Disputed/)
  })

  it('says nothing when nobody has reported', () => {
    expect(claimStatus(match())).toBeNull()
  })
})
