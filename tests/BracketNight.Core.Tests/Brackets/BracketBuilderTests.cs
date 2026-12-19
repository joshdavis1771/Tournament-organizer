using BracketNight.Core.Brackets;
using BracketNight.Core.Entities;
using BracketNight.Core.Enums;

namespace BracketNight.Core.Tests.Brackets;

public class BracketBuilderTests
{
  public static TheoryData<int> PlayerCounts()
  {
    var data = new TheoryData<int>();
    for (var count = 2; count <= 32; count++)
    {
      data.Add(count);
    }

    return data;
  }

  [Theory]
  [InlineData(2, 2)]
  [InlineData(3, 4)]
  [InlineData(4, 4)]
  [InlineData(5, 8)]
  [InlineData(8, 8)]
  [InlineData(9, 16)]
  [InlineData(17, 32)]
  [InlineData(32, 32)]
  [InlineData(33, 64)]
  public void BracketSize_IsTheNextPowerOfTwo(int players, int expected)
  {
    Assert.Equal(expected, BracketBuilder.BracketSize(players));
  }

  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  public void BracketSize_NeedsAtLeastTwoPlayers(int players)
  {
    Assert.Throws<ArgumentOutOfRangeException>(() => BracketBuilder.BracketSize(players));
  }

  [Fact]
  public void SeedOrder_ForEight_KeepsTopSeedsApart()
  {
    Assert.Equal([1, 8, 4, 5, 2, 7, 3, 6], BracketBuilder.SeedOrder(8));
  }

  [Theory]
  [InlineData(2)]
  [InlineData(4)]
  [InlineData(8)]
  [InlineData(16)]
  [InlineData(32)]
  public void SeedOrder_UsesEverySeedOnce_AndPairsAddUpToSizePlusOne(int size)
  {
    var order = BracketBuilder.SeedOrder(size);

    Assert.Equal(Enumerable.Range(1, size), order.Order());
    for (var i = 0; i < size; i += 2)
    {
      Assert.Equal(size + 1, order[i] + order[i + 1]);
    }
  }

  [Theory]
  [MemberData(nameof(PlayerCounts))]
  public void Build_CreatesOneMatchPerRoundSlot(int players)
  {
    var size = BracketBuilder.BracketSize(players);
    var matches = BracketBuilder.Build(TestData.EntriesBySeed(players));

    Assert.Equal(size - 1, matches.Count);
    Assert.Equal(BracketBuilder.RoundCount(size), matches.Max(m => m.Round));
    Assert.Equal(size / 2, matches.Count(m => m.Round == 1));
  }

  [Theory]
  [MemberData(nameof(PlayerCounts))]
  public void Build_PutsEveryPlayerInRoundOneExactlyOnce(int players)
  {
    var entries = TestData.EntriesBySeed(players);
    var roundOne = BracketBuilder.Build(entries).Where(m => m.Round == 1).ToList();

    var placed = roundOne
      .SelectMany(m => new[] { m.PlayerOneEntry, m.PlayerTwoEntry })
      .OfType<Entry>()
      .ToList();

    Assert.Equal(players, placed.Count);
    Assert.Equal(entries.Select(e => e.Id).Order(), placed.Select(e => e.Id).Order());
  }

  [Theory]
  [MemberData(nameof(PlayerCounts))]
  public void Build_GivesByesToTheTopSeeds(int players)
  {
    var size = BracketBuilder.BracketSize(players);
    var byes = BracketBuilder.Build(TestData.EntriesBySeed(players)).Where(m => m.IsBye).ToList();

    Assert.Equal(size - players, byes.Count);
    Assert.Equal(Enumerable.Range(1, size - players), byes.Select(m => m.PlayerOneEntry!.Seed!.Value).Order());
    Assert.All(byes, bye =>
    {
      Assert.Equal(1, bye.Round);
      Assert.Null(bye.PlayerTwoEntry);
      Assert.Equal(MatchStatus.Finished, bye.Status);
      Assert.Same(bye.PlayerOneEntry, bye.WinnerEntry);
    });
  }

  [Theory]
  [MemberData(nameof(PlayerCounts))]
  public void Build_NeverPairsTwoByes(int players)
  {
    var roundOne = BracketBuilder.Build(TestData.EntriesBySeed(players)).Where(m => m.Round == 1);

    Assert.All(roundOne, match => Assert.NotNull(match.PlayerOneEntry));
  }

  [Theory]
  [MemberData(nameof(PlayerCounts))]
  public void Build_SendsByeWinnersIntoRoundTwo(int players)
  {
    var matches = BracketBuilder.Build(TestData.EntriesBySeed(players));

    foreach (var bye in matches.Where(m => m.IsBye))
    {
      var next = bye.NextMatch!;
      var slot = bye.FeedsPlayerOneSlot ? next.PlayerOneEntry : next.PlayerTwoEntry;
      Assert.Same(bye.WinnerEntry, slot);
    }
  }

  [Theory]
  [MemberData(nameof(PlayerCounts))]
  public void Build_SetsStatuses(int players)
  {
    var matches = BracketBuilder.Build(TestData.EntriesBySeed(players));

    // Real round one matches can be played straight away
    Assert.All(matches.Where(m => m.Round == 1 && !m.IsBye), m => Assert.Equal(MatchStatus.Ready, m.Status));

    // A later match is Ready only when two byes fed it, otherwise it waits
    Assert.All(matches.Where(m => m.Round > 1), m =>
      Assert.Equal(m.HasBothPlayers ? MatchStatus.Ready : MatchStatus.Waiting, m.Status));
  }

  [Theory]
  [MemberData(nameof(PlayerCounts))]
  public void Build_LinksEachMatchToTheNextRound(int players)
  {
    var matches = BracketBuilder.Build(TestData.EntriesBySeed(players));
    var lastRound = matches.Max(m => m.Round);

    foreach (var match in matches)
    {
      if (match.Round == lastRound)
      {
        Assert.Null(match.NextMatch);
      }
      else
      {
        Assert.NotNull(match.NextMatch);
        Assert.Equal(match.Round + 1, match.NextMatch.Round);
        Assert.Equal((match.Position + 1) / 2, match.NextMatch.Position);
      }
    }

    // Every match after round one is fed by exactly two matches
    Assert.All(matches.Where(m => m.Round > 1), next =>
      Assert.Equal(2, matches.Count(m => m.NextMatch == next)));
  }

  [Theory]
  [MemberData(nameof(PlayerCounts))]
  public void Build_KeepsSeedsOneAndTwoInOppositeHalves(int players)
  {
    var roundOne = BracketBuilder.Build(TestData.EntriesBySeed(players)).Where(m => m.Round == 1).ToList();
    var half = roundOne.Count / 2;

    int PositionOf(int seed) => roundOne.Single(m => m.PlayerOneEntry?.Seed == seed || m.PlayerTwoEntry?.Seed == seed).Position;

    if (roundOne.Count == 1)
    {
      // Two players: they meet in the final, which is the only match
      return;
    }

    Assert.True(PositionOf(1) <= half);
    Assert.True(PositionOf(2) > half);
  }

  [Theory]
  [InlineData(1, 1, "Final")]
  [InlineData(1, 2, "Semi-finals")]
  [InlineData(2, 2, "Final")]
  [InlineData(1, 3, "Quarter-finals")]
  [InlineData(1, 4, "Round of 16")]
  [InlineData(1, 5, "Round of 32")]
  [InlineData(2, 5, "Round of 16")]
  public void RoundName_NamesRoundsFromTheFinalBackwards(int round, int totalRounds, string expected)
  {
    Assert.Equal(expected, BracketBuilder.RoundName(round, totalRounds));
  }
}
