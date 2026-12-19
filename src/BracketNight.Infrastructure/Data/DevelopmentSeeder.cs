using BracketNight.Core.Brackets;
using BracketNight.Core.Entities;
using BracketNight.Core.Ratings;
using BracketNight.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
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

  // Every demo account signs in with its email (sam@example.com, alex@example.com, ...)
  // and this password. Sam organises the demo tournaments. Development only.
  public const string DemoPassword = "BracketNight1";

  public static string DemoEmail(string gamerTag) => $"{gamerTag.ToLowerInvariant()}@example.com";

  public static async Task SeedAsync(IServiceProvider services, ILogger logger)
  {
    var db = services.GetRequiredService<BracketNightDbContext>();
    if (await db.Games.AnyAsync())
    {
      return;
    }

    var now = services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;

    var userManager = services.GetRequiredService<UserManager<AppUser>>();
    var players = new List<Player>();
    foreach (var tag in GamerTags)
    {
      var user = new AppUser { UserName = DemoEmail(tag), Email = DemoEmail(tag), EmailConfirmed = true };
      var result = await userManager.CreateAsync(user, DemoPassword);
      if (!result.Succeeded)
      {
        throw new InvalidOperationException($"Couldn't create demo user {tag}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
      }

      players.Add(new Player { UserId = user.Id, GamerTag = tag });
    }

    var games = GameNames.Select(name => new Game { Name = name }).ToList();
    db.Games.AddRange(games);
    db.Players.AddRange(players);
    await db.SaveChangesAsync();
    var organiserId = players[0].UserId;

    var streetFighter = games[0];
    var ratings = new Dictionary<int, Rating>();

    // 1. A finished 12-player tournament two weeks ago. Seeds 1-4 get byes.
    var finished = NewTournament("Street Fighter Season Opener", streetFighter, organiserId, maxPlayers: 16, startsAt: now.AddDays(-14));
    JoinAll(finished, players, finished.StartsAt.AddDays(-3));
    finished.Start(new Dictionary<int, int>());
    PlayAll(finished, ratings, streetFighter.Id, finished.StartsAt, stopAfter: int.MaxValue);
    db.Tournaments.Add(finished);

    // 2. An 8-player tournament in progress tonight, seeded by the ratings from the first one
    var live = NewTournament("Friday Night Fights", streetFighter, organiserId, maxPlayers: 8, startsAt: now.AddHours(-1));
    JoinAll(live, players.Take(8), live.StartsAt.AddDays(-2));
    live.Start(ratings.ToDictionary(r => r.Key, r => r.Value.Value));
    PlayAll(live, ratings, streetFighter.Id, live.StartsAt, stopAfter: 3);
    db.Tournaments.Add(live);

    // 3. An open tournament next week, waiting for sign-ups
    var open = NewTournament("Mario Kart Cup", games[2], organiserId, maxPlayers: 16, startsAt: now.AddDays(7));
    JoinAll(open, players.Skip(4).Take(5), now.AddDays(-1));
    db.Tournaments.Add(open);

    db.Ratings.AddRange(ratings.Values);
    await db.SaveChangesAsync();

    logger.LogInformation(
      "Added demo data: {Games} games, {Players} players and 3 tournaments. Sign in as {Email} / {Password}. Join code for the open one: {JoinCode}",
      games.Count, players.Count, DemoEmail(GamerTags[0]), DemoPassword, open.JoinCode);
  }

  private static Tournament NewTournament(string name, Game game, string organiserId, int maxPlayers, DateTime startsAt) => new()
  {
    Name = name,
    Game = game,
    GameId = game.Id,
    OrganiserId = organiserId,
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
