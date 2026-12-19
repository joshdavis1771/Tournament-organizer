using BracketNight.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BracketNight.Infrastructure.Data.Configurations;

public class EntryConfiguration : IEntityTypeConfiguration<Entry>
{
  public void Configure(EntityTypeBuilder<Entry> builder)
  {
    // A player can enter a tournament only once
    builder.HasIndex(entry => new { entry.TournamentId, entry.PlayerId }).IsUnique();

    builder.HasOne(entry => entry.Player)
      .WithMany()
      .HasForeignKey(entry => entry.PlayerId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
