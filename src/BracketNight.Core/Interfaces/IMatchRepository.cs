using BracketNight.Core.Entities;

namespace BracketNight.Core.Interfaces;

public interface IMatchRepository
{
  Task<int?> GetTournamentIdAsync(int matchId);

  // Every finished match of a game, apart from one tournament's (which the caller
  // already has in memory), with its players' entries loaded. Tracked.
  Task<List<Match>> GetFinishedForGameAsync(int gameId, int excludingTournamentId);
}
