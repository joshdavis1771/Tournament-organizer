using BracketNight.Core.Entities;
namespace BracketNight.Api.Dtos;
public static class Mappings
{
  public static GameResponse ToResponse(this Game game) =>
    new(game.Id, game.Name);
  public static PlayerResponse ToResponse(this Player player) =>
    new(player.Id, player.GamerTag);
  public static TournamentResponse ToResponse(this Tournament t) =>
    new(t.Id, t.GameId, t.Name, t.StartsAt, t.Format, t.MaxPlayers, t.JoinCode, t.Status);
}