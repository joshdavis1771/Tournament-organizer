import { useEffect, useRef, useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import * as api from '../api/endpoints'
import type { Match, ReportOutcome, Tournament } from '../api/types'
import { ErrorMessage } from './ErrorMessage'
import type { MatchAction } from './matchRules'

interface ReportScoreFormProps {
  tournament: Tournament
  match: Match
  action: Exclude<MatchAction, null>
  onClose: () => void
}

const outcomeMessages: Record<ReportOutcome, string> = {
  recorded: 'Result saved. The winner moves on.',
  awaitingOpponent: 'Score sent. It counts once your opponent sends the same score.',
  disputed: 'Your opponent sent a different score. The organiser will decide.',
}

export function ReportScoreForm({ tournament, match, action, onClose }: ReportScoreFormProps) {
  const queryClient = useQueryClient()
  const [scoreOne, setScoreOne] = useState(match.scoreOne?.toString() ?? '')
  const [scoreTwo, setScoreTwo] = useState(match.scoreTwo?.toString() ?? '')
  const [message, setMessage] = useState<string | null>(null)

  // Keyboard and screen reader users are taken to the form when it opens, and to the
  // message once it's saved, so it's read out (the Save button they were on has gone)
  const headingRef = useRef<HTMLHeadingElement>(null)
  const messageRef = useRef<HTMLParagraphElement>(null)
  useEffect(() => {
    if (message) messageRef.current?.focus()
    else headingRef.current?.focus()
  }, [message])

  const mutation = useMutation({
    mutationFn: async () => {
      const one = Number(scoreOne)
      const two = Number(scoreTwo)
      if (action === 'correct') {
        return { outcome: 'recorded' as const, tournament: await api.correctResult(match.id, one, two) }
      }
      return api.reportResult(match.id, one, two)
    },
    onSuccess: ({ outcome, tournament: updated }) => {
      // The API sends back the whole tournament, so update the page without another request
      queryClient.setQueryData(['tournament', tournament.id], updated)
      queryClient.invalidateQueries({ queryKey: ['tournaments'] })
      setMessage(outcomeMessages[outcome])
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    setMessage(null)
    mutation.mutate()
  }

  // Once saved, show what happened instead of the form
  if (message) {
    return (
      <div className="panel report-form">
        <p role="status" className="success" ref={messageRef} tabIndex={-1}>{message}</p>
        <div className="actions">
          <button type="button" className="secondary" onClick={onClose}>Close</button>
        </div>
      </div>
    )
  }

  return (
    <form className="panel report-form" onSubmit={submit} aria-label="Match score">
      <h3 ref={headingRef} tabIndex={-1}>{action === 'report' ? 'Report the score' : 'Correct the result'}</h3>
      {action === 'correct' && (
        <p className="muted">If the winner changes, matches they've played since are undone.</p>
      )}
      <div className="score-inputs">
        <label>
          {match.playerOne?.gamerTag}
          <input type="number" min={0} required value={scoreOne} onChange={(e) => setScoreOne(e.target.value)} />
        </label>
        <span aria-hidden="true">–</span>
        <label>
          {match.playerTwo?.gamerTag}
          <input type="number" min={0} required value={scoreTwo} onChange={(e) => setScoreTwo(e.target.value)} />
        </label>
      </div>
      <ErrorMessage error={mutation.error} />
      <div className="actions">
        <button type="submit" disabled={mutation.isPending}>{mutation.isPending ? 'Saving…' : 'Save'}</button>
        <button type="button" className="secondary" onClick={onClose}>Close</button>
      </div>
    </form>
  )
}
