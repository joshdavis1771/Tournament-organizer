using BracketNight.Core.Entities;

namespace BracketNight.Core.Interfaces;

public interface ITournamentRepository
{
  // Newest first, with the game loaded. Read-only.
  Task<IReadOnlyList<Tournament>> GetAllAsync();

  // With the game, entries (and their players) and matches loaded. Tracked.
  Task<Tournament?> GetByIdAsync(int id);
  Task<Tournament?> GetByJoinCodeAsync(string joinCode);
  Task<bool> JoinCodeExistsAsync(string joinCode);
  void Add(Tournament tournament);
  void Remove(Tournament tournament);
}
