using BracketNight.Core.Entities;

namespace BracketNight.Core.Interfaces;
public interface IGameRepository
{
  Task<IReadOnlyList<Game>>GetAllAsync();
  Task<Game?>GetByIdAsync(int id);
  Task<Game>AddAsync(Game game);
  Task<bool>UpdateAsync(Game game);
  Task<bool>DeleteAsync(int id);
}