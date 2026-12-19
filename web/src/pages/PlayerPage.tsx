import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router'
import * as api from '../api/endpoints'
import { ErrorMessage } from '../components/ErrorMessage'
import { formatDate } from '../format'

export function PlayerPage() {
  const id = Number(useParams().id)
  const profile = useQuery({ queryKey: ['player', id], queryFn: () => api.getPlayer(id) })

  if (profile.isPending) return <p className="muted">Loading…</p>
  if (profile.error) return <ErrorMessage error={profile.error} />

  const p = profile.data
  return (
    <>
      <h1>{p.gamerTag}</h1>

      <dl className="stats">
        <div><dt>Tournaments</dt><dd>{p.tournamentsPlayed}</dd></div>
        <div><dt>Tournaments won</dt><dd>{p.tournamentsWon}</dd></div>
        <div><dt>Matches won</dt><dd>{p.matchesWon}</dd></div>
        <div><dt>Matches lost</dt><dd>{p.matchesLost}</dd></div>
      </dl>

      <h2 id="ratings-heading">Ratings</h2>
      {p.ratings.length === 0 ? <p className="muted">No rated matches yet.</p> : (
        // On a narrow screen the table scrolls sideways on its own, not the whole page.
        // tabIndex lets keyboard users scroll it too.
        <div className="table-scroll" role="region" aria-labelledby="ratings-heading" tabIndex={0}>
          <table>
            <thead>
              <tr><th scope="col">Game</th><th scope="col">Rating</th><th scope="col">Played</th><th scope="col">W–L</th></tr>
            </thead>
            <tbody>
              {p.ratings.map((r) => (
                <tr key={r.gameId}>
                  <td><Link to={`/leaderboard?game=${r.gameId}`}>{r.gameName}</Link></td>
                  <td>{r.rating}</td>
                  <td>{r.matchesPlayed}</td>
                  <td>{r.wins}–{r.losses}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <h2 id="recent-heading">Recent matches</h2>
      {p.recentMatches.length === 0 ? <p className="muted">No matches yet.</p> : (
        <div className="table-scroll" role="region" aria-labelledby="recent-heading" tabIndex={0}>
          <table>
            <thead>
              <tr><th scope="col">Result</th><th scope="col">Opponent</th><th scope="col">Tournament</th><th scope="col">Rating</th><th scope="col">Date</th></tr>
            </thead>
            <tbody>
              {p.recentMatches.map((m) => (
                <tr key={m.matchId}>
                  <td className={m.won ? 'won' : 'lost'}>{m.won ? 'Won' : 'Lost'} {m.scoreFor}–{m.scoreAgainst}</td>
                  <td><Link to={`/players/${m.opponentPlayerId}`}>{m.opponentGamerTag}</Link></td>
                  <td><Link to={`/tournaments/${m.tournamentId}`}>{m.tournamentName}</Link></td>
                  <td>{m.ratingChange === null ? '' : `${m.ratingChange >= 0 ? '+' : ''}${m.ratingChange}`}</td>
                  <td>{formatDate(m.finishedAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
