using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BracketNight.Infrastructure.Data;

public static class DatabaseInitialiser
{
  // Runs once at startup.
  // SQLite: creates the database from the model (migrations are written for SQL Server).
  // SQL Server: schema changes come from "dotnet ef database update" locally and the
  // migration bundle in the pipeline, so this only checks that's been done.
  // In Development it then adds demo data if the database is empty.
  public static async Task InitialiseDatabaseAsync(this IServiceProvider services, IHostEnvironment environment)
  {
    await using var scope = services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<BracketNightDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitialiser));

    if (db.Database.IsSqlite())
    {
      await db.Database.EnsureCreatedAsync();
    }
    else if (environment.IsDevelopment())
    {
      try
      {
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count > 0)
        {
          logger.LogWarning(
            "The database is missing {Count} migration(s): {Migrations}. Run \"dotnet ef database update --project ../BracketNight.Infrastructure\" from src/BracketNight.Api.",
            pending.Count, string.Join(", ", pending));
          return;
        }
      }
      catch (Exception ex)
      {
        logger.LogError(ex,
          "Couldn't reach SQL Server. Is Docker running (\"docker compose up -d\") and is the connection string set with dotnet user-secrets?");
        return;
      }
    }

    if (environment.IsDevelopment())
    {
      await DevelopmentSeeder.SeedAsync(scope.ServiceProvider, logger);
    }
  }
}
