using BracketNight.Core.Brackets;

namespace BracketNight.Core.Tests.Brackets;

public class SeedingTests
{
  [Fact]
  public void AssignSeeds_PutsHighestRatingFirst()
  {
    var tournament = TestData.OpenTournament(4);
    var ratings = new Dictionary<int, int> { [1] = 900, [2] = 1200, [3] = 1100, [4] = 1000 };

    var seeded = Seeding.AssignSeeds(tournament.Entries, ratings);

    Assert.Equal([2, 3, 4, 1], seeded.Select(e => e.PlayerId));
    Assert.Equal([1, 2, 3, 4], seeded.Select(e => e.Seed!.Value));
  }

  [Fact]
  public void AssignSeeds_UsesTheDefaultRatingForNewPlayers()
  {
    var tournament = TestData.OpenTournament(3);
    var ratings = new Dictionary<int, int> { [1] = 990, [3] = 1010 };

    var seeded = Seeding.AssignSeeds(tournament.Entries, ratings);

    // Player 2 has no rating yet, so counts as 1000
    Assert.Equal([3, 2, 1], seeded.Select(e => e.PlayerId));
  }

  [Fact]
  public void AssignSeeds_BreaksTiesByWhoJoinedFirst()
  {
    var tournament = TestData.OpenTournament(3);

    var seeded = Seeding.AssignSeeds(tournament.Entries, new Dictionary<int, int>());

    Assert.Equal([1, 2, 3], seeded.Select(e => e.PlayerId));
  }
}
