import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { match, tournament } from '../test/fixtures'
import { ReportScoreForm } from './ReportScoreForm'

const renderForm = () => {
  const t = tournament({ isOrganiser: true, rounds: [{ round: 1, name: 'Final', matches: [match()] }] })
  render(
    <QueryClientProvider client={new QueryClient()}>
      <ReportScoreForm tournament={t} match={match()} action="report" onClose={vi.fn()} />
    </QueryClientProvider>,
  )
  return t
}

describe('ReportScoreForm', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('takes focus when it opens, so keyboard users land in the form', () => {
    renderForm()
    expect(screen.getByRole('heading', { name: 'Report the score' })).toHaveFocus()
  })

  it('labels each score with the player’s gamer tag', () => {
    renderForm()
    expect(screen.getByLabelText('Alex')).toBeInTheDocument()
    expect(screen.getByLabelText('Sam')).toBeInTheDocument()
  })

  it('moves focus to the result message once saved, so it is read out', async () => {
    const t = renderForm()
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(JSON.stringify(t), { status: 200 })))

    await userEvent.type(screen.getByLabelText('Alex'), '2')
    await userEvent.type(screen.getByLabelText('Sam'), '1')
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))

    const message = await screen.findByRole('status')
    expect(message).toHaveTextContent('Result saved')
    expect(message).toHaveFocus()
  })
})
