using BracketNight.Core.Enums;
namespace BracketNight.Core.Entities;
public class Tournament : IEntity
{
  public int Id{ get; set; }
  public int GameId{ get; set; }
  public string OrganiserId{ get; set; } = string.Empty;
  public string Name{ get; set; } = string.Empty;
  public DateTime StartsAt { get; set; }
  public TournamentFormat Format { get; set; } = TournamentFormat.SingleElimination;
  public int MaxPlayers { get; set; }
  public string JoinCode { get; set; } = string.Empty;
  public TournamentStatus Status { get; set; } = TournamentStatus.Open;
}