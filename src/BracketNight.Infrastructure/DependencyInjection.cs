using BracketNight.Core.Interfaces;
using BracketNight.Infrastructure.Data;
using BracketNight.Infrastructure.Identity;
using BracketNight.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BracketNight.Infrastructure;

public static class DependencyInjection
{
  // "SqlServer" (the default) or "Sqlite". SQLite needs no Docker, so it's handy for
  // a quick local run, and the integration tests use it.
  public const string ProviderKey = "Database:Provider";

  public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
  {
    var provider = configuration[ProviderKey] ?? DatabaseProvider.SqlServer;
    var connectionString = configuration.GetConnectionString("Default");

    services.AddDbContext<BracketNightDbContext>(options =>
    {
      if (DatabaseProvider.IsSqlite(provider))
      {
        options.UseSqlite(connectionString ?? "Data Source=bracketnight-dev.db");
      }
      else
      {
        // The connection string comes from user-secrets locally and Key Vault in Azure.
        // It can be missing at design time: "dotnet ef migrations add" never connects.
        options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
      }
    });

    // The DbContext is the unit of work: one SaveChangesAsync per request
    services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<BracketNightDbContext>());
    services.AddScoped<IGameRepository, GameRepository>();
    services.AddScoped<IPlayerRepository, PlayerRepository>();
    services.AddScoped<ITournamentRepository, TournamentRepository>();
    services.AddScoped<IMatchRepository, MatchRepository>();
    services.AddScoped<IRatingRepository, RatingRepository>();

    // ASP.NET Core Identity: accounts stored in the same database. AddApiEndpoints adds
    // the SignInManager and the token providers that bearer-token sign-in needs.
    services
      .AddIdentityCore<AppUser>(options =>
      {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
      })
      .AddEntityFrameworkStores<BracketNightDbContext>()
      .AddApiEndpoints();
    services.AddScoped<AccountService>();

    return services;
  }
}

public static class DatabaseProvider
{
  public const string SqlServer = "SqlServer";
  public const string Sqlite = "Sqlite";

  public static bool IsSqlite(string? provider) =>
    string.Equals(provider, Sqlite, StringComparison.OrdinalIgnoreCase);
}
