using BracketNight.Core.Entities;

namespace BracketNight.Core.Interfaces;

// Add and Remove only stage the change: IUnitOfWork.SaveChangesAsync writes it.
// Entities returned by GetByIdAsync are tracked, so changing a property and
// saving is enough to update them.
public interface IGameRepository
{
  Task<IReadOnlyList<Game>> GetAllAsync();
  Task<Game?> GetByIdAsync(int id);
  Task<bool> ExistsAsync(int id);
  Task<bool> NameExistsAsync(string name, int? exceptId = null);
  Task<bool> HasTournamentsAsync(int id);
  void Add(Game game);
  void Remove(Game game);
}
