using BracketNight.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BracketNight.Infrastructure.Data;

// Demo data so the app has something to show in Development. Only runs on an empty database.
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

  public static async Task SeedAsync(IServiceProvider services, ILogger logger)
  {
    var db = services.GetRequiredService<BracketNightDbContext>();
    if (await db.Games.AnyAsync())
    {
      return;
    }

    db.Games.AddRange(GameNames.Select(name => new Game { Name = name }));
    db.Players.AddRange(GamerTags.Select((tag, i) => new Player { UserId = $"demo-user-{i + 1}", GamerTag = tag }));
    await db.SaveChangesAsync();

    logger.LogInformation("Added demo data: {Games} games and {Players} players", GameNames.Length, GamerTags.Length);
  }
}
