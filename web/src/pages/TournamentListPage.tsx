import { useState, type FormEvent } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router'
import * as api from '../api/endpoints'
import type { TournamentStatus } from '../api/types'
import { useAuth } from '../auth/useAuth'
import { ErrorMessage } from '../components/ErrorMessage'
import { formatDate } from '../format'

const statusLabels: Record<TournamentStatus, string> = {
  Open: 'Open to join',
  InProgress: 'In progress',
  Finished: 'Finished',
}

export function TournamentListPage() {
  const { player } = useAuth()
  const tournaments = useQuery({ queryKey: ['tournaments'], queryFn: api.getTournaments })

  return (
    <>
      <div className="page-title">
        <h1>Tournaments</h1>
        {player && <Link to="/tournaments/new" className="button">New tournament</Link>}
      </div>

      {player ? <JoinForm /> : (
        <p className="panel"><Link to="/sign-in">Sign in</Link> to join a tournament with a code, or run your own.</p>
      )}

      {tournaments.isPending && <p className="muted">Loading…</p>}
      <ErrorMessage error={tournaments.error} />
      {tournaments.data?.length === 0 && <p className="muted">No tournaments yet.</p>}

      <ul className="card-list">
        {tournaments.data?.map((t) => (
          <li key={t.id} className="card">
            <h2><Link to={`/tournaments/${t.id}`}>{t.name}</Link></h2>
            <p className="muted">{t.gameName} · {formatDate(t.startsAt)}</p>
            <p>
              <span className={`badge ${t.status}`}>{statusLabels[t.status]}</span>{' '}
              {t.playerCount} / {t.maxPlayers} players
            </p>
          </li>
        ))}
      </ul>
    </>
  )
}

function JoinForm() {
  const navigate = useNavigate()
  const [code, setCode] = useState('')
  const join = useMutation({
    mutationFn: () => api.joinTournament(code),
    onSuccess: (tournament) => navigate(`/tournaments/${tournament.id}`),
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    join.mutate()
  }

  return (
    <form className="panel inline-form" onSubmit={submit}>
      <label>
        Join code
        <input
          value={code}
          onChange={(e) => setCode(e.target.value.toUpperCase())}
          maxLength={6}
          required
          autoComplete="off"
          placeholder="ABC123"
        />
      </label>
      <button type="submit" disabled={join.isPending}>Join</button>
      <ErrorMessage error={join.error} />
    </form>
  )
}
