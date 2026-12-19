using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;
using BracketNight.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BracketNight.Infrastructure.Repositories;

public class PlayerRepository(BracketNightDbContext db) : IPlayerRepository
{
  public async Task<IReadOnlyList<Player>> GetAllAsync() =>
    await db.Players.AsNoTracking().OrderBy(player => player.GamerTag).ToListAsync();

  public Task<Player?> GetByIdAsync(int id) =>
    db.Players.FirstOrDefaultAsync(player => player.Id == id);

  public Task<bool> GamerTagExistsAsync(string gamerTag, int? exceptId = null) =>
    db.Players.AnyAsync(player => player.GamerTag == gamerTag && player.Id != exceptId);

  public void Add(Player player) => db.Players.Add(player);
}
