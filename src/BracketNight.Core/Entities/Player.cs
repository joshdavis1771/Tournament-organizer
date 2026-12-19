namespace BracketNight.Core.Entities;
public class Player
{
  public int Id{ get; set; }
  public string UserId{ get; set; } = string.Empty; // Linked to a real account
  public string GamerTag{ get; set; } = string.Empty;
}