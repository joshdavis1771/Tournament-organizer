using BracketNight.Core.Entities;

namespace BracketNight.Api.Dtos;

public static class Mappings
{
  public static GameResponse ToResponse(this Game game) =>
    new(game.Id, game.Name);

  public static PlayerResponse ToResponse(this Player player) =>
    new(player.Id, player.GamerTag);

  public static TournamentResponse ToResponse(this Tournament t) =>
    new(t.Id, t.GameId, t.Game?.Name ?? "", t.Name, t.StartsAt, t.Format, t.MaxPlayers,
      t.Entries.Count, t.JoinCode, t.Status);

  public static TournamentDetailResponse ToDetailResponse(this Tournament t) =>
    new(t.Id, t.GameId, t.Game?.Name ?? "", t.Name, t.StartsAt, t.Format, t.MaxPlayers,
      t.JoinCode, t.Status,
      t.Entries
        .OrderBy(entry => entry.Seed ?? int.MaxValue)
        .ThenBy(entry => entry.JoinedAt)
        .Select(entry => entry.ToResponse())
        .ToList());

  public static EntryResponse ToResponse(this Entry entry) =>
    new(entry.Id, entry.PlayerId, entry.Player.GamerTag, entry.Seed);
}
