using BracketNight.Core.Entities;
using BracketNight.Core.ReadModels;

namespace BracketNight.Core.Interfaces;

public interface IPlayerRepository
{
  Task<IReadOnlyList<Player>> GetAllAsync();
  Task<Player?> GetByIdAsync(int id);
  Task<Player?> GetByUserIdAsync(string userId);
  Task<bool> GamerTagExistsAsync(string gamerTag, int? exceptId = null);
  void Add(Player player);

  // Read-only: ratings, totals and recent matches for the profile page
  Task<PlayerProfile?> GetProfileAsync(int id, int recentMatches = 10);
}
