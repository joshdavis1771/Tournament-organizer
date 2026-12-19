using BracketNight.Core.Entities;
using BracketNight.Core.Enums;

namespace BracketNight.Core.Brackets;

// Builds a single elimination bracket. Plain C#, no database or web code, so it's
// easy to test with lots of player counts.
public static class BracketBuilder
{
  // The bracket size is the next power of two: 5 players play in a bracket of 8
  public static int BracketSize(int playerCount)
  {
    if (playerCount < 2)
    {
      throw new ArgumentOutOfRangeException(nameof(playerCount), "A bracket needs at least 2 players.");
    }

    var size = 2;
    while (size < playerCount)
    {
      size *= 2;
    }

    return size;
  }

  public static int RoundCount(int bracketSize) => (int)Math.Log2(bracketSize);

  // The order seeds appear down the first round, so that seeds 1 and 2 can only meet in
  // the final, 1-4 only in the semi-finals, and so on. Each pair adds up to size + 1.
  //   size 4: 1, 4, 2, 3                 -> 1v4, 2v3
  //   size 8: 1, 8, 4, 5, 2, 7, 3, 6     -> 1v8, 4v5, 2v7, 3v6
  public static IReadOnlyList<int> SeedOrder(int bracketSize)
  {
    List<int> order = [1, 2];
    while (order.Count < bracketSize)
    {
      var nextSize = order.Count * 2;
      order = order.SelectMany(seed => new[] { seed, nextSize + 1 - seed }).ToList();
    }

    return order;
  }

  // entriesBySeed[0] is seed 1. Seeds past the number of players are byes, so the top
  // seeds get the byes, and a bye never meets another bye.
  public static List<Match> Build(IReadOnlyList<Entry> entriesBySeed)
  {
    var size = BracketSize(entriesBySeed.Count);
    var rounds = RoundCount(size);

    // Create every match, round by round
    var matchesByRound = new List<List<Match>>();
    for (var round = 1; round <= rounds; round++)
    {
      var matchCount = size >> round;
      matchesByRound.Add(Enumerable.Range(1, matchCount)
        .Select(position => new Match { Round = round, Position = position, Status = MatchStatus.Waiting })
        .ToList());
    }

    // Link each match to the one its winner goes to: positions 1 and 2 feed position 1, and so on
    for (var round = 0; round < rounds - 1; round++)
    {
      foreach (var match in matchesByRound[round])
      {
        match.NextMatch = matchesByRound[round + 1][(match.Position - 1) / 2];
      }
    }

    // Place the seeds in round 1
    var order = SeedOrder(size);
    foreach (var match in matchesByRound[0])
    {
      var topSeed = order[(match.Position - 1) * 2];
      var bottomSeed = order[(match.Position - 1) * 2 + 1];
      match.PlayerOneEntry = EntryForSeed(entriesBySeed, topSeed);
      match.PlayerTwoEntry = EntryForSeed(entriesBySeed, bottomSeed);
    }

    // Byes finish straight away and send the player into round 2
    foreach (var match in matchesByRound[0])
    {
      if (match.PlayerTwoEntry is null)
      {
        match.IsBye = true;
        match.Status = MatchStatus.Finished;
        match.WinnerEntry = match.PlayerOneEntry;
        MatchProgression.AdvanceWinner(match);
      }
      else
      {
        match.Status = MatchStatus.Ready;
      }
    }

    return matchesByRound.SelectMany(round => round).ToList();
  }

  public static string RoundName(int round, int totalRounds) => (totalRounds - round) switch
  {
    0 => "Final",
    1 => "Semi-finals",
    2 => "Quarter-finals",
    _ => $"Round of {1 << (totalRounds - round + 1)}"
  };

  private static Entry? EntryForSeed(IReadOnlyList<Entry> entriesBySeed, int seed) =>
    seed <= entriesBySeed.Count ? entriesBySeed[seed - 1] : null;
}
