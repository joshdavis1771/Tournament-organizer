using BracketNight.Core.Entities;
using BracketNight.Core.Services;
using BracketNight.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BracketNight.Infrastructure.Data.Configurations;

public class TournamentConfiguration : IEntityTypeConfiguration<Tournament>
{
  public void Configure(EntityTypeBuilder<Tournament> builder)
  {
    builder.Property(t => t.Name).HasMaxLength(100).IsRequired();
    builder.Property(t => t.OrganiserId).HasMaxLength(450).IsRequired();
    builder.HasOne<AppUser>()
      .WithMany()
      .HasForeignKey(t => t.OrganiserId)
      .OnDelete(DeleteBehavior.Restrict);
    builder.Property(t => t.JoinCode).HasMaxLength(JoinCodeGenerator.Length).IsRequired();
    builder.HasIndex(t => t.JoinCode).IsUnique();

    // Store enums as readable text rather than numbers
    builder.Property(t => t.Format).HasConversion<string>().HasMaxLength(30);
    builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

    // A game can't be deleted while tournaments use it
    builder.HasOne(t => t.Game)
      .WithMany()
      .HasForeignKey(t => t.GameId)
      .OnDelete(DeleteBehavior.Restrict);

    builder.HasMany(t => t.Entries)
      .WithOne(entry => entry.Tournament)
      .HasForeignKey(entry => entry.TournamentId)
      .OnDelete(DeleteBehavior.Cascade);

    builder.Ignore(t => t.IsFull);
    builder.Ignore(t => t.RoundCount);
    builder.Ignore(t => t.Final);
  }
}
