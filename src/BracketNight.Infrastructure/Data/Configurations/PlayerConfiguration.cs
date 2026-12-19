using BracketNight.Core.Entities;
using BracketNight.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BracketNight.Infrastructure.Data.Configurations;

public class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
  public void Configure(EntityTypeBuilder<Player> builder)
  {
    builder.Property(player => player.GamerTag).HasMaxLength(30).IsRequired();
    builder.HasIndex(player => player.GamerTag).IsUnique();

    // One player per account. Core doesn't know about AppUser, so there's no
    // navigation property, just the foreign key.
    builder.Property(player => player.UserId).HasMaxLength(450).IsRequired();
    builder.HasIndex(player => player.UserId).IsUnique();
    builder.HasOne<AppUser>()
      .WithOne()
      .HasForeignKey<Player>(player => player.UserId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
