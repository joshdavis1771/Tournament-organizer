using BracketNight.Core.Entities;

namespace BracketNight.Core.Interfaces;
public interface IPlayerRepository
{
  Task<IReadOnlyList<Player>> GetAllAsync();
  Task<Player?> GetByIdAsync(int id);
  Task<Player> AddAsync(Player player);
  Task<bool> UpdateAsync(Player player);
  Task<bool> DeleteAsync(int id);
}
