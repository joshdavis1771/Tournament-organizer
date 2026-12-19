import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import type { Tournament } from '../api/types'
import { match, player, tournament } from '../test/fixtures'
import { Bracket } from './Bracket'

// Four players: Alex beat Sam in semi 1, semi 2 is ready, the final waits for its winner
const fourPlayers = (overrides: Partial<Tournament> = {}) =>
  tournament({
    rounds: [
      {
        round: 1,
        name: 'Semi-finals',
        matches: [
          match({ id: 1, status: 'Finished', scoreOne: 2, scoreTwo: 0, winnerEntryId: 1, playerOneRatingChange: 16, playerTwoRatingChange: -16 }),
          match({ id: 2, position: 2, playerOne: player(3, 'Jordan'), playerTwo: player(4, 'Riley') }),
        ],
      },
      {
        round: 2,
        name: 'Final',
        matches: [match({ id: 3, round: 2, playerOne: player(1, 'Alex'), playerTwo: null, status: 'Waiting' })],
      },
    ],
    ...overrides,
  })

const renderBracket = (t: Tournament, onSelectMatch = vi.fn()) =>
  render(
    <MemoryRouter>
      <Bracket tournament={t} selectedMatchId={null} onSelectMatch={onSelectMatch} />
    </MemoryRouter>,
  )

describe('Bracket', () => {
  it('shows a column for each round', () => {
    renderBracket(fourPlayers())
    expect(screen.getByRole('region', { name: 'Semi-finals' })).toBeInTheDocument()
    expect(screen.getByRole('region', { name: 'Final' })).toBeInTheDocument()
  })

  it('marks the winner and shows the rating changes', () => {
    renderBracket(fourPlayers())
    const semis = screen.getByRole('region', { name: 'Semi-finals' })
    expect(within(semis).getByText('(winner)').parentElement).toHaveTextContent('Alex')
    expect(within(semis).getByText('+16')).toBeInTheDocument()
    expect(within(semis).getByText('-16')).toBeInTheDocument()
  })

  it('shows TBD for a slot still waiting for a winner', () => {
    renderBracket(fourPlayers())
    expect(within(screen.getByRole('region', { name: 'Final' })).getByText('TBD')).toBeInTheDocument()
  })

  it('shows a Report button only on the signed-in player’s own match', async () => {
    const onSelect = vi.fn()
    renderBracket(fourPlayers({ myEntryId: 3 }), onSelect)

    const buttons = screen.getAllByRole('button', { name: /^Report score/ })
    expect(buttons).toHaveLength(1)

    await userEvent.click(buttons[0])
    expect(onSelect).toHaveBeenCalledWith(expect.objectContaining({ id: 2 }))
  })

  it('names the match on each button, for screen readers', () => {
    renderBracket(fourPlayers({ isOrganiser: true }))

    expect(screen.getByRole('button', { name: 'Correct result: Alex v Sam' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Report score: Jordan v Riley' })).toBeInTheDocument()
  })

  it('shows no buttons to someone watching', () => {
    renderBracket(fourPlayers())
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
  })

  it('explains the bracket is coming before the tournament starts', () => {
    renderBracket(tournament({ status: 'Open' }))
    expect(screen.getByText(/appears when the organiser starts/)).toBeInTheDocument()
  })
})
