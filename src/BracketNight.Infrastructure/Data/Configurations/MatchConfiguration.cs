using BracketNight.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BracketNight.Infrastructure.Data.Configurations;

public class MatchConfiguration : IEntityTypeConfiguration<Match>
{
  public void Configure(EntityTypeBuilder<Match> builder)
  {
    builder.Property(match => match.Status).HasConversion<string>().HasMaxLength(20);
    builder.HasIndex(match => new { match.TournamentId, match.Round, match.Position }).IsUnique();

    // Deleting a tournament deletes its matches. Everything else is NO ACTION: SQL Server
    // refuses more than one cascade path to the same table (Tournament -> Entries and
    // Tournament -> Matches -> Entries), and a match can't cascade into itself.
    builder.HasOne(match => match.Tournament)
      .WithMany(tournament => tournament.Matches)
      .HasForeignKey(match => match.TournamentId)
      .OnDelete(DeleteBehavior.Cascade);

    builder.HasOne(match => match.PlayerOneEntry)
      .WithMany()
      .HasForeignKey(match => match.PlayerOneEntryId)
      .OnDelete(DeleteBehavior.NoAction);

    builder.HasOne(match => match.PlayerTwoEntry)
      .WithMany()
      .HasForeignKey(match => match.PlayerTwoEntryId)
      .OnDelete(DeleteBehavior.NoAction);

    builder.HasOne(match => match.WinnerEntry)
      .WithMany()
      .HasForeignKey(match => match.WinnerEntryId)
      .OnDelete(DeleteBehavior.NoAction);

    builder.HasOne(match => match.ClaimedByEntry)
      .WithMany()
      .HasForeignKey(match => match.ClaimedByEntryId)
      .OnDelete(DeleteBehavior.NoAction);

    builder.HasOne(match => match.NextMatch)
      .WithMany()
      .HasForeignKey(match => match.NextMatchId)
      .OnDelete(DeleteBehavior.NoAction);

    builder.Ignore(match => match.FeedsPlayerOneSlot);
    builder.Ignore(match => match.HasBothPlayers);
  }
}
