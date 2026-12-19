using BracketNight.Core.Entities;
using BracketNight.Core.Enums;
using BracketNight.Core.Interfaces;
using BracketNight.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BracketNight.Infrastructure.Repositories;

public class MatchRepository(BracketNightDbContext db) : IMatchRepository
{
  public Task<int?> GetTournamentIdAsync(int matchId) =>
    db.Matches
      .Where(m => m.Id == matchId)
      .Select(m => (int?)m.TournamentId)
      .FirstOrDefaultAsync();

  public Task<List<Match>> GetFinishedForGameAsync(int gameId, int excludingTournamentId) =>
    db.Matches
      .Where(m => m.Tournament.GameId == gameId
        && m.TournamentId != excludingTournamentId
        && m.Status == MatchStatus.Finished
        && !m.IsBye)
      .Include(m => m.PlayerOneEntry)
      .Include(m => m.PlayerTwoEntry)
      .Include(m => m.WinnerEntry)
      .ToListAsync();
}
