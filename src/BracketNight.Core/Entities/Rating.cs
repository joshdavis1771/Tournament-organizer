namespace BracketNight.Core.Entities;

// A player's Elo rating in one game. Ratings are per game, so being good at
// one game doesn't change your rating in another.
public class Rating
{
  public const int StartingValue = 1000;

  public int PlayerId { get; set; }
  public Player Player { get; set; } = null!;
  public int GameId { get; set; }
  public Game Game { get; set; } = null!;

  public int Value { get; set; } = StartingValue;
  public int MatchesPlayed { get; set; }
  public int Wins { get; set; }

  public int Losses => MatchesPlayed - Wins;

  public void Reset()
  {
    Value = StartingValue;
    MatchesPlayed = 0;
    Wins = 0;
  }
}
