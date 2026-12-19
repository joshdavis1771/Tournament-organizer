using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;

namespace BracketNight.Infrastructure.InMemory;
public class InMemoryTournamentRepository : InMemoryRepository<Tournament>, ITournamentRepository
{
}
