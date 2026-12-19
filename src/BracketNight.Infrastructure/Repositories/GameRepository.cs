using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;
using BracketNight.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BracketNight.Infrastructure.Repositories;

public class GameRepository(BracketNightDbContext db) : IGameRepository
{
  public async Task<IReadOnlyList<Game>> GetAllAsync() =>
    await db.Games.AsNoTracking().OrderBy(game => game.Name).ToListAsync();

  public Task<Game?> GetByIdAsync(int id) =>
    db.Games.FirstOrDefaultAsync(game => game.Id == id);

  public Task<bool> ExistsAsync(int id) =>
    db.Games.AnyAsync(game => game.Id == id);

  public Task<bool> NameExistsAsync(string name, int? exceptId = null) =>
    db.Games.AnyAsync(game => game.Name == name && game.Id != exceptId);

  public Task<bool> HasTournamentsAsync(int id) =>
    db.Tournaments.AnyAsync(tournament => tournament.GameId == id);

  public void Add(Game game) => db.Games.Add(game);

  public void Remove(Game game) => db.Games.Remove(game);
}
