using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;

namespace BracketNight.Infrastructure.InMemory;
public class InMemoryGameRepository : InMemoryRepository<Game>, IGameRepository
{
  public InMemoryGameRepository()
  {
    // A few games so there's something to use after every restart
    Add(new Game { Name = "Street Fighter 6" });
    Add(new Game { Name = "Rocket League" });
    Add(new Game { Name = "Mario Kart 8 Deluxe" });
  }
}
