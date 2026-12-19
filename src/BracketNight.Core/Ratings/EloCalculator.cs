namespace BracketNight.Core.Ratings;

// The Elo rating system: beating a stronger player is worth more than beating a weaker one.
// https://en.wikipedia.org/wiki/Elo_rating_system
public static class EloCalculator
{
  // How far one match can move a rating. 32 is a common choice for casual play.
  public const int KFactor = 32;

  // The chance (0 to 1) that a player with `rating` beats a player with `opponentRating`.
  // 400 points apart means the stronger player is expected to win 10 times out of 11.
  public static double ExpectedScore(int rating, int opponentRating) =>
    1.0 / (1.0 + Math.Pow(10, (opponentRating - rating) / 400.0));

  // Points the winner gains and the loser loses, so the total never changes.
  // Equal ratings give 16; an upset gives more, an expected win gives less.
  public static int PointsExchanged(int winnerRating, int loserRating) =>
    (int)Math.Round(KFactor * (1 - ExpectedScore(winnerRating, loserRating)), MidpointRounding.AwayFromZero);
}
