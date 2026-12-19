using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;
using BracketNight.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BracketNight.Infrastructure.Data;

// IdentityDbContext adds the AspNetUsers, AspNetRoles and related tables, so accounts
// live in the same database as everything else
public class BracketNightDbContext(DbContextOptions<BracketNightDbContext> options)
  : IdentityDbContext<AppUser>(options), IUnitOfWork
{
  public DbSet<Game> Games => Set<Game>();
  public DbSet<Player> Players => Set<Player>();
  public DbSet<Tournament> Tournaments => Set<Tournament>();
  public DbSet<Entry> Entries => Set<Entry>();
  public DbSet<Match> Matches => Set<Match>();
  public DbSet<Rating> Ratings => Set<Rating>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    // Configures the Identity tables
    base.OnModelCreating(modelBuilder);

    // Picks up every IEntityTypeConfiguration in Data/Configurations
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(BracketNightDbContext).Assembly);
  }

  protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
  {
    // Every DateTime is stored as UTC. Databases drop DateTimeKind, so mark values
    // as UTC when they're read back, which makes the JSON end in "Z".
    configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
  }

  private class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.ToUniversalTime(),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

  private class NullableUtcDateTimeConverter() : ValueConverter<DateTime?, DateTime?>(
    value => value.HasValue ? value.Value.ToUniversalTime() : value,
    value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
}
