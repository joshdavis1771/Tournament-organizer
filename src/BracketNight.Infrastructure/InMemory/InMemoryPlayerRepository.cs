using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;

namespace BracketNight.Infrastructure.InMemory;
public class InMemoryPlayerRepository : InMemoryRepository<Player>, IPlayerRepository
{
}
