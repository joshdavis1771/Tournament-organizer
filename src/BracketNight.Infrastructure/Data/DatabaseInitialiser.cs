using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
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
      await CreateSqliteDatabaseAsync(db, logger);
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

  // EnsureCreated doesn't update an existing database, so a SQLite file made by an older
  // version of the model would break the app. A fingerprint of the schema is stored in
  // the file; if the model has changed since, the database is thrown away and made again.
  // Only ever used for local SQLite databases, never SQL Server.
  private static async Task CreateSqliteDatabaseAsync(BracketNightDbContext db, ILogger logger)
  {
    var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(db.Database.GenerateCreateScript())));

    if (!await db.Database.EnsureCreatedAsync())
    {
      var stored = await ReadFingerprintAsync(db);
      if (stored == fingerprint)
      {
        return;
      }

      logger.LogWarning("The local SQLite database was made for an older schema, so it's being recreated.");
      await db.Database.EnsureDeletedAsync();
      await db.Database.EnsureCreatedAsync();
    }

    await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS __SchemaFingerprint (Value TEXT NOT NULL)");
    await db.Database.ExecuteSqlRawAsync("DELETE FROM __SchemaFingerprint");
    await db.Database.ExecuteSqlAsync($"INSERT INTO __SchemaFingerprint (Value) VALUES ({fingerprint})");
  }

  private static async Task<string?> ReadFingerprintAsync(BracketNightDbContext db)
  {
    try
    {
      return await db.Database
        .SqlQueryRaw<string>("SELECT Value FROM __SchemaFingerprint")
        .FirstOrDefaultAsync();
    }
    catch (Exception)
    {
      // No fingerprint table: the file predates this check
      return null;
    }
  }
}
