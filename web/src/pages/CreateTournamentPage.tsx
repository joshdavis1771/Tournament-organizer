import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import * as api from '../api/endpoints'
import { ErrorMessage } from '../components/ErrorMessage'

export function CreateTournamentPage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const games = useQuery({ queryKey: ['games'], queryFn: api.getGames })

  const [name, setName] = useState('')
  const [gameId, setGameId] = useState('')
  const [startsAt, setStartsAt] = useState('')
  const [maxPlayers, setMaxPlayers] = useState('8')

  const create = useMutation({
    mutationFn: () =>
      api.createTournament({
        name,
        gameId: Number(gameId),
        // The input gives local time with no zone, e.g. "2026-12-31T19:00"; send it as UTC
        startsAt: new Date(startsAt).toISOString(),
        maxPlayers: Number(maxPlayers),
      }),
    onSuccess: (tournament) => {
      queryClient.invalidateQueries({ queryKey: ['tournaments'] })
      navigate(`/tournaments/${tournament.id}`)
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    create.mutate()
  }

  return (
    <>
      <h1>New tournament</h1>
      <form className="panel form" onSubmit={submit}>
        <label>
          Name
          <input value={name} onChange={(e) => setName(e.target.value)} required maxLength={100} />
        </label>
        <label>
          Game
          <select value={gameId} onChange={(e) => setGameId(e.target.value)} required>
            <option value="">Choose a game</option>
            {games.data?.map((game) => (
              <option key={game.id} value={game.id}>{game.name}</option>
            ))}
          </select>
        </label>
        <label>
          Starts
          <input type="datetime-local" value={startsAt} onChange={(e) => setStartsAt(e.target.value)} required />
        </label>
        <label>
          Most players
          <input type="number" min={2} max={64} value={maxPlayers} onChange={(e) => setMaxPlayers(e.target.value)} required />
        </label>
        <ErrorMessage error={create.error ?? games.error} />
        <button type="submit" disabled={create.isPending}>Create</button>
      </form>
    </>
  )
}
