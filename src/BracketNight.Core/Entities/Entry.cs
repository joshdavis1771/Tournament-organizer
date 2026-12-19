namespace BracketNight.Core.Entities;

// A player's place in one tournament
public class Entry
{
  public int Id { get; set; }
  public int TournamentId { get; set; }
  public Tournament Tournament { get; set; } = null!;
  public int PlayerId { get; set; }
  public Player Player { get; set; } = null!;

  // Set when the tournament starts: 1 is the highest-rated player
  public int? Seed { get; set; }
  public DateTime JoinedAt { get; set; }
}
