using BracketNight.Core.Entities;
using BracketNight.Core.ReadModels;

namespace BracketNight.Core.Interfaces;

public interface IRatingRepository
{
  // Tracked, so changes are saved with the unit of work
  Task<List<Rating>> GetForPlayersAsync(int gameId, IEnumerable<int> playerIds);
  Task<List<Rating>> GetAllForGameAsync(int gameId);
  void Add(Rating rating);

  // Read-only: the top-rated players who have played at least one match
  Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardAsync(int gameId, int top);
}
