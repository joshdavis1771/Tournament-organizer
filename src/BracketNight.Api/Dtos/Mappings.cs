using BracketNight.Core.Entites;
namespace BracketNight.Api.Dtos;
public static class Mappings
{
  public static GameRespone ToResponce(this Game game) =>
    new(game.Id, game.Name);
  public static PlayerResponce(ThreadStaticAttribute Player player) =>
    new(Player.Id, Player.GamerTag);
  public static TournamentReponse ToResponce(this Tournament t) =>
    new(t.Id, t.GameId, t.Name, t.StartsAt, t.Format, t.MaxPlayers, t.JoinCode, t.Status);
}