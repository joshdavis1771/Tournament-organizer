using BracketNight.Core.Brackets;
using BracketNight.Core.Entities;
using BracketNight.Core.Ratings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BracketNight.Infrastructure.Data;

// Demo data so the bracket and leaderboard have something to show in Development.
// Only runs on an empty database. It uses the real bracket and rating code, so the
// demo tournaments are built exactly the way real ones are.
public static class DevelopmentSeeder
{
  public static readonly string[] GameNames =
  [
    "Street Fighter 6",
    "Rocket League",
    "Mario Kart 8 Deluxe",
    "Tekken 8",
    "Super Smash Bros. Ultimate"
  ];

  public static readonly string[] GamerTags =
  [
    "Sam", "Alex", "Jordan", "Riley", "Casey", "Morgan",
    "Taylor", "Jamie", "Quinn", "Avery", "Rowan", "Kai"
  ];

  // The demo players' account ids. Sam (demo-user-1) organises the demo tournaments.
  public static string DemoUserId(int index) => $"demo-user-{index + 1}";

  public static async Task SeedAsync(IServiceProvider services, ILogger logger)
  {
    var db = services.GetRequiredService<BracketNightDbContext>();
    if (await db.Games.AnyAsync())
    {
      return;
    }

    var now = services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;

    var games = GameNames.Select(name => new Game { Name = name }).ToList();
    var players = GamerTags.Select((tag, i) => new Player { UserId = DemoUserId(i), GamerTag = tag }).ToList();
    db.Games.AddRange(games);
    db.Players.AddRange(players);
    await db.SaveChangesAsync();

    var streetFighter = games[0];
    var ratings = new Dictionary<int, Rating>();

    // 1. A finished 12-player tournament two weeks ago. Seeds 1-4 get byes.
    var finished = NewTournament("Street Fighter Season Opener", streetFighter, maxPlayers: 16, startsAt: now.AddDays(-14));
    JoinAll(finished, players, finished.StartsAt.AddDays(-3));
    finished.Start(new Dictionary<int, int>());
    PlayAll(finished, ratings, streetFighter.Id, finished.StartsAt, stopAfter: int.MaxValue);
    db.Tournaments.Add(finished);

    // 2. An 8-player tournament in progress tonight, seeded by the ratings from the first one
    var live = NewTournament("Friday Night Fights", streetFighter, maxPlayers: 8, startsAt: now.AddHours(-1));
    JoinAll(live, players.Take(8), live.StartsAt.AddDays(-2));
    live.Start(ratings.ToDictionary(r => r.Key, r => r.Value.Value));
    PlayAll(live, ratings, streetFighter.Id, live.StartsAt, stopAfter: 3);
    db.Tournaments.Add(live);

    // 3. An open tournament next week, waiting for sign-ups
    var open = NewTournament("Mario Kart Cup", games[2], maxPlayers: 16, startsAt: now.AddDays(7));
    JoinAll(open, players.Skip(4).Take(5), now.AddDays(-1));
    db.Tournaments.Add(open);

    db.Ratings.AddRange(ratings.Values);
    await db.SaveChangesAsync();

    logger.LogInformation(
      "Added demo data: {Games} games, {Players} players and 3 tournaments. Join code for the open one: {JoinCode}",
      games.Count, players.Count, open.JoinCode);
  }

  private static Tournament NewTournament(string name, Game game, int maxPlayers, DateTime startsAt) => new()
  {
    Name = name,
    Game = game,
    GameId = game.Id,
    OrganiserId = DemoUserId(0),
    MaxPlayers = maxPlayers,
    StartsAt = startsAt,
    JoinCode = Core.Services.JoinCodeGenerator.Generate()
  };

  private static void JoinAll(Tournament tournament, IEnumerable<Player> players, DateTime firstJoin)
  {
    var joinedAt = firstJoin;
    foreach (var player in players)
    {
      tournament.AddEntry(player, joinedAt);
      joinedAt = joinedAt.AddMinutes(7);
    }
  }

  // Plays matches round by round. The higher seed usually wins, with an upset in
  // every third match so the ratings spread out.
  private static void PlayAll(Tournament tournament, Dictionary<int, Rating> ratings, int gameId, DateTime start, int stopAfter)
  {
    var played = 0;
    var finishedAt = start;
    foreach (var match in tournament.Matches.OrderBy(m => m.Round).ThenBy(m => m.Position))
    {
      if (match.IsBye || played >= stopAfter)
      {
        continue;
      }

      var upset = (match.Round + match.Position) % 3 == 0;
      var playerOneWins = (match.PlayerOneEntry!.Seed < match.PlayerTwoEntry!.Seed) != upset;
      var loserScore = played % 2;
      var (scoreOne, scoreTwo) = playerOneWins ? (2, loserScore) : (loserScore, 2);

      finishedAt = finishedAt.AddMinutes(20);
      MatchProgression.Report(tournament, match, scoreOne, scoreTwo, finishedAt);
      RatingCalculator.Apply(match,
        RatingFor(match.PlayerOneEntry.Player, ratings, gameId),
        RatingFor(match.PlayerTwoEntry.Player, ratings, gameId));
      played++;
    }
  }

  private static Rating RatingFor(Player player, Dictionary<int, Rating> ratings, int gameId)
  {
    if (!ratings.TryGetValue(player.Id, out var rating))
    {
      rating = new Rating { Player = player, PlayerId = player.Id, GameId = gameId };
      ratings[player.Id] = rating;
    }

    return rating;
  }
}
