using BracketNight.Core.Entities;

namespace BracketNight.Core.Interfaces;

public interface IPlayerRepository
{
  Task<IReadOnlyList<Player>> GetAllAsync();
  Task<Player?> GetByIdAsync(int id);
  Task<bool> GamerTagExistsAsync(string gamerTag, int? exceptId = null);
  void Add(Player player);
}
