using BracketNight.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BracketNight.Infrastructure.Data.Configurations;

public class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
  public void Configure(EntityTypeBuilder<Player> builder)
  {
    builder.Property(player => player.UserId).HasMaxLength(450).IsRequired();
    builder.Property(player => player.GamerTag).HasMaxLength(30).IsRequired();
    builder.HasIndex(player => player.GamerTag).IsUnique();
  }
}
