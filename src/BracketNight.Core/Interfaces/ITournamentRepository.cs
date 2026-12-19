using BracketNight.Core.Entities;

namespace BracketNight.Core.Interfaces;
public interface ITournamentRepository
{
  Task<IReadOnlyList<Tournament>> GetAllAsync();
  Task<Tournament?> GetByIdAsync(int id);
  Task<Tournament> AddAsync(Tournament tournament);
  Task<bool> UpdateAsync(Tournament tournament);
  Task<bool> DeleteAsync(int id);
  // Stage 2 adds: Task<Tournament?> GetByJoinCodeAsync(string joinCode);
}
