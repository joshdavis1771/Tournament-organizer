using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;
using BracketNight.Core.ReadModels;
using BracketNight.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BracketNight.Infrastructure.Repositories;

public class RatingRepository(BracketNightDbContext db) : IRatingRepository
{
  public Task<List<Rating>> GetForPlayersAsync(int gameId, IEnumerable<int> playerIds)
  {
    var ids = playerIds.ToList();
    return db.Ratings.Where(r => r.GameId == gameId && ids.Contains(r.PlayerId)).ToListAsync();
  }

  public Task<List<Rating>> GetAllForGameAsync(int gameId) =>
    db.Ratings.Where(r => r.GameId == gameId).ToListAsync();

  public void Add(Rating rating) => db.Ratings.Add(rating);

  public async Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardAsync(int gameId, int top)
  {
    var rows = await db.Ratings
      .AsNoTracking()
      .Where(r => r.GameId == gameId && r.MatchesPlayed > 0)
      .OrderByDescending(r => r.Value)
      .ThenByDescending(r => r.Wins)
      .ThenBy(r => r.Player.GamerTag)
      .Take(top)
      .Select(r => new { r.PlayerId, r.Player.GamerTag, r.Value, r.MatchesPlayed, r.Wins })
      .ToListAsync();

    return rows
      .Select((r, index) => new LeaderboardRow(index + 1, r.PlayerId, r.GamerTag, r.Value, r.MatchesPlayed, r.Wins, r.MatchesPlayed - r.Wins))
      .ToList();
  }
}
