using BracketNight.Core.Entities;

namespace BracketNight.Core.Tests;

// Builds in-memory tournaments for tests. Nothing here touches a database.
public static class TestData
{
  public static readonly DateTime Start = new(2026, 12, 1, 19, 0, 0, DateTimeKind.Utc);

  public static Player Player(int id) => new() { Id = id, UserId = $"user-{id}", GamerTag = $"P{id}" };

  // Players 1..count, joined in that order
  public static Tournament OpenTournament(int playerCount, int maxPlayers = 64)
  {
    var tournament = new Tournament { Id = 1, GameId = 1, Name = "Test", MaxPlayers = maxPlayers, OrganiserId = "organiser" };
    for (var i = 1; i <= playerCount; i++)
    {
      var entry = tournament.AddEntry(Player(i), Start.AddMinutes(i));
      entry.Id = i;
    }

    return tournament;
  }

  // Started with every player on the default rating, so seed N is player N
  public static Tournament StartedTournament(int playerCount)
  {
    var tournament = OpenTournament(playerCount);
    tournament.Start(new Dictionary<int, int>());
    var id = 1;
    foreach (var match in tournament.Matches.OrderBy(m => m.Round).ThenBy(m => m.Position))
    {
      match.Id = id++;
    }

    return tournament;
  }

  public static List<Entry> EntriesBySeed(int count) =>
    Enumerable.Range(1, count)
      .Select(i => new Entry { Id = i, PlayerId = i, Player = Player(i), Seed = i, JoinedAt = Start.AddMinutes(i) })
      .ToList();

  public static Match MatchAt(this Tournament tournament, int round, int position) =>
    tournament.Matches.Single(m => m.Round == round && m.Position == position);

  public static Entry EntryForPlayer(this Tournament tournament, int playerId) =>
    tournament.Entries.Single(e => e.PlayerId == playerId);
}
