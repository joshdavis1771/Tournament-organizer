import { useRef, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router'
import * as api from '../api/endpoints'
import type { Match, Tournament } from '../api/types'
import { Bracket } from '../components/Bracket'
import { ErrorMessage } from '../components/ErrorMessage'
import { matchAction, type MatchAction } from '../components/matchRules'
import { ReportScoreForm } from '../components/ReportScoreForm'
import { formatDate } from '../format'

export function TournamentPage() {
  const id = Number(useParams().id)
  const tournament = useQuery({
    queryKey: ['tournament', id],
    queryFn: () => api.getTournament(id),
    // Pick up results other players report while the page is open
    refetchInterval: 15_000,
  })
  // The match whose score form is open. The action is remembered from when it was
  // opened, so the form stays up to show its message after the match finishes.
  const [selected, setSelected] = useState<{ matchId: number; action: Exclude<MatchAction, null> } | null>(null)
  const bracketHeadingRef = useRef<HTMLHeadingElement>(null)

  if (tournament.isPending) return <p className="muted">Loading…</p>
  if (tournament.error) return <ErrorMessage error={tournament.error} />

  const t = tournament.data
  const selectedMatch = t.rounds.flatMap((r) => r.matches).find((m) => m.id === selected?.matchId)
  const selectMatch = (match: Match) => {
    const action = matchAction(t, match)
    if (action) setSelected({ matchId: match.id, action })
  }
  // Put keyboard focus back on the match's button, or on the Bracket heading if the
  // button has gone (a player's button disappears once their match is finished)
  const closeForm = () => {
    const matchId = selected?.matchId
    setSelected(null)
    setTimeout(() => {
      const button = document.querySelector<HTMLElement>(`[data-match-id="${matchId}"]`)
      ;(button ?? bracketHeadingRef.current)?.focus()
    })
  }
  const champion = t.status === 'Finished' ? findChampion(t) : null

  return (
    <>
      <div className="page-title">
        <div>
          <h1>{t.name}</h1>
          <p className="muted">{t.gameName} · {formatDate(t.startsAt)} · {t.entries.length} / {t.maxPlayers} players</p>
        </div>
      </div>

      {champion && <p className="panel champion">🏆 {champion} won the tournament</p>}
      {t.joinCode && t.status === 'Open' && (
        <p className="panel">
          Join code: <strong className="join-code">{t.joinCode}</strong>
          <span className="muted"> Share it with the players you want in.</span>
        </p>
      )}
      {t.isOrganiser && t.status === 'Open' && <OrganiserControls tournament={t} />}

      <h2 ref={bracketHeadingRef} tabIndex={-1}>Bracket</h2>
      {selected && selectedMatch && (
        <ReportScoreForm
          key={selectedMatch.id}
          tournament={t}
          match={selectedMatch}
          action={selected.action}
          onClose={closeForm}
        />
      )}
      <Bracket tournament={t} selectedMatchId={selected?.matchId ?? null} onSelectMatch={selectMatch} />

      <h2>Players</h2>
      <EntryList tournament={t} />
    </>
  )
}

function OrganiserControls({ tournament }: { tournament: Tournament }) {
  const queryClient = useQueryClient()
  const start = useMutation({
    mutationFn: () => api.startTournament(tournament.id),
    onSuccess: (updated) => {
      queryClient.setQueryData(['tournament', tournament.id], updated)
      queryClient.invalidateQueries({ queryKey: ['tournaments'] })
    },
  })

  return (
    <div className="panel">
      <p>When everyone has joined, start the tournament. Players are seeded by rating and the bracket is drawn.</p>
      <button type="button" onClick={() => start.mutate()} disabled={start.isPending || tournament.entries.length < 2}>
        Start tournament
      </button>
      {tournament.entries.length < 2 && <span className="muted"> You need at least 2 players.</span>}
      <ErrorMessage error={start.error} />
    </div>
  )
}

function EntryList({ tournament }: { tournament: Tournament }) {
  const queryClient = useQueryClient()
  const remove = useMutation({
    mutationFn: (entryId: number) => api.removeEntry(tournament.id, entryId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['tournament', tournament.id] }),
  })
  const canRemove = tournament.isOrganiser && tournament.status === 'Open'

  if (tournament.entries.length === 0) return <p className="muted">Nobody has joined yet.</p>

  return (
    <>
      <ErrorMessage error={remove.error} />
      <ol className="entries">
        {tournament.entries.map((entry) => (
          <li key={entry.id}>
            {entry.seed && <span className="seed">{entry.seed}</span>}
            <Link to={`/players/${entry.playerId}`}>{entry.gamerTag}</Link>
            {entry.id === tournament.myEntryId && <span className="muted"> (you)</span>}
            {canRemove && (
              <button
                type="button"
                className="link-button"
                onClick={() => remove.mutate(entry.id)}
                aria-label={`Remove ${entry.gamerTag}`}
              >
                Remove
              </button>
            )}
          </li>
        ))}
      </ol>
    </>
  )
}

function findChampion(t: Tournament): string | null {
  const final = t.rounds.at(-1)?.matches[0]
  const winner = [final?.playerOne, final?.playerTwo].find((p) => p && p.entryId === final?.winnerEntryId)
  return winner?.gamerTag ?? null
}
