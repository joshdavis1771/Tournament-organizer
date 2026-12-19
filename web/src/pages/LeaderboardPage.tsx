import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import * as api from '../api/endpoints'
import { ErrorMessage } from '../components/ErrorMessage'

export function LeaderboardPage() {
  const [params, setParams] = useSearchParams()
  const games = useQuery({ queryKey: ['games'], queryFn: api.getGames })

  // The chosen game lives in the URL (?game=2), so a leaderboard can be shared
  const gameId = Number(params.get('game')) || games.data?.[0]?.id
  const leaderboard = useQuery({
    queryKey: ['leaderboard', gameId],
    queryFn: () => api.getLeaderboard(gameId!),
    enabled: gameId !== undefined,
  })

  return (
    <>
      <div className="page-title">
        <h1>Leaderboard</h1>
        <label className="inline-label">
          Game
          <select value={gameId ?? ''} onChange={(e) => setParams({ game: e.target.value })}>
            {games.data?.map((game) => (
              <option key={game.id} value={game.id}>{game.name}</option>
            ))}
          </select>
        </label>
      </div>

      <ErrorMessage error={games.error ?? leaderboard.error} />
      {leaderboard.isPending && gameId !== undefined && <p className="muted">Loading…</p>}
      {leaderboard.data?.length === 0 && <p className="muted">Nobody has played a rated match in this game yet.</p>}

      {leaderboard.data && leaderboard.data.length > 0 && (
        <table>
          <thead>
            <tr><th scope="col">#</th><th scope="col">Player</th><th scope="col">Rating</th><th scope="col">Played</th><th scope="col">W–L</th></tr>
          </thead>
          <tbody>
            {leaderboard.data.map((row) => (
              <tr key={row.playerId}>
                <td>{row.rank}</td>
                <td><Link to={`/players/${row.playerId}`}>{row.gamerTag}</Link></td>
                <td>{row.rating}</td>
                <td>{row.matchesPlayed}</td>
                <td>{row.wins}–{row.losses}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  )
}
