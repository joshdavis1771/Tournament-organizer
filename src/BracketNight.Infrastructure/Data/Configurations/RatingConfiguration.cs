using BracketNight.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BracketNight.Infrastructure.Data.Configurations;

public class RatingConfiguration : IEntityTypeConfiguration<Rating>
{
  public void Configure(EntityTypeBuilder<Rating> builder)
  {
    // One rating per player per game
    builder.HasKey(rating => new { rating.PlayerId, rating.GameId });

    // For the leaderboard: a game's ratings, highest first
    builder.HasIndex(rating => new { rating.GameId, rating.Value });

    builder.HasOne(rating => rating.Player)
      .WithMany()
      .HasForeignKey(rating => rating.PlayerId)
      .OnDelete(DeleteBehavior.Restrict);

    builder.HasOne(rating => rating.Game)
      .WithMany()
      .HasForeignKey(rating => rating.GameId)
      .OnDelete(DeleteBehavior.Restrict);

    builder.Ignore(rating => rating.Losses);
  }
}
