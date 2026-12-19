import { Link } from 'react-router'
import type { Match, MatchPlayer, Tournament } from '../api/types'
import { claimStatus, matchAction } from './matchRules'

interface BracketProps {
  tournament: Tournament
  selectedMatchId: number | null
  onSelectMatch: (match: Match) => void
}

// One column per round, first round on the left
export function Bracket({ tournament, selectedMatchId, onSelectMatch }: BracketProps) {
  if (tournament.rounds.length === 0) {
    return <p className="muted">The bracket appears when the organiser starts the tournament.</p>
  }

  return (
    <div className="bracket">
      {tournament.rounds.map((round) => (
        <section key={round.round} className="round" aria-label={round.name}>
          <h3>{round.name}</h3>
          <ol>
            {round.matches.map((match) => (
              <li key={match.id}>
                <MatchCard
                  match={match}
                  tournament={tournament}
                  selected={match.id === selectedMatchId}
                  onSelect={() => onSelectMatch(match)}
                />
              </li>
            ))}
          </ol>
        </section>
      ))}
    </div>
  )
}

interface MatchCardProps {
  match: Match
  tournament: Tournament
  selected: boolean
  onSelect: () => void
}

function MatchCard({ match, tournament, selected, onSelect }: MatchCardProps) {
  const action = matchAction(tournament, match)
  const claim = claimStatus(match)

  return (
    <article className={`match${selected ? ' selected' : ''}${match.isDisputed ? ' disputed' : ''}`}>
      <Slot match={match} player={match.playerOne} score={match.scoreOne} ratingChange={match.playerOneRatingChange} />
      <Slot match={match} player={match.playerTwo} score={match.scoreTwo} ratingChange={match.playerTwoRatingChange} />
      {claim && <p className="claim">{claim}</p>}
      {action && (
        // data-match-id lets the page put focus back here when the score form closes
        <button type="button" className="small" onClick={onSelect} data-match-id={match.id}>
          {action === 'report' ? 'Report score' : 'Correct result'}
          {/* Screen readers hear which match the button is for, not just "Report score" again and again */}
          <span className="visually-hidden">: {match.playerOne?.gamerTag} v {match.playerTwo?.gamerTag}</span>
        </button>
      )}
    </article>
  )
}

interface SlotProps {
  match: Match
  player: MatchPlayer | null
  score: number | null
  ratingChange: number | null
}

function Slot({ match, player, score, ratingChange }: SlotProps) {
  if (!player) {
    return <div className="slot empty">{match.isBye ? 'Bye' : 'TBD'}</div>
  }

  const won = match.winnerEntryId === player.entryId
  return (
    <div className={`slot${won ? ' winner' : ''}`}>
      <span className="seed">{player.seed}</span>
      <Link to={`/players/${player.playerId}`} className="name">{player.gamerTag}</Link>
      {won && <span className="visually-hidden"> (winner)</span>}
      {ratingChange !== null && (
        <span className={`rating-change ${ratingChange >= 0 ? 'up' : 'down'}`}>
          {ratingChange >= 0 ? '+' : ''}{ratingChange}
        </span>
      )}
      <span className="score">{score ?? ''}</span>
    </div>
  )
}
