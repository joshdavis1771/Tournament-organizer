using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;
using BracketNight.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BracketNight.Infrastructure.Repositories;

public class TournamentRepository(BracketNightDbContext db) : ITournamentRepository
{
  public async Task<IReadOnlyList<Tournament>> GetAllAsync() =>
    await db.Tournaments
      .AsNoTracking()
      .Include(t => t.Game)
      .Include(t => t.Entries)
      .OrderByDescending(t => t.StartsAt)
      .ToListAsync();

  public Task<Tournament?> GetByIdAsync(int id) =>
    WithDetails().FirstOrDefaultAsync(t => t.Id == id);

  public Task<Tournament?> GetByJoinCodeAsync(string joinCode) =>
    WithDetails().FirstOrDefaultAsync(t => t.JoinCode == joinCode);

  public Task<bool> JoinCodeExistsAsync(string joinCode) =>
    db.Tournaments.AnyAsync(t => t.JoinCode == joinCode);

  public void Add(Tournament tournament) => db.Tournaments.Add(tournament);

  public void Remove(Tournament tournament) => db.Tournaments.Remove(tournament);

  private IQueryable<Tournament> WithDetails() =>
    db.Tournaments
      .Include(t => t.Game)
      .Include(t => t.Entries).ThenInclude(entry => entry.Player)
      .Include(t => t.Matches)
      .AsSplitQuery();
}
