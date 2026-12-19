using BracketNight.Core.Entities;

namespace BracketNight.Core.Ratings;

public static class RatingCalculator
{
  // Updates both players' ratings after a finished match and records the change on
  // the match, so a player's profile can show "+12" next to it
  public static void Apply(Match match, Rating playerOne, Rating playerTwo)
  {
    if (match.WinnerEntry is null || match.PlayerOneEntry is null || match.PlayerTwoEntry is null || match.IsBye)
    {
      throw new InvalidOperationException("Only a finished match between two players changes ratings.");
    }

    var playerOneWon = match.WinnerEntry == match.PlayerOneEntry;
    var (winner, loser) = playerOneWon ? (playerOne, playerTwo) : (playerTwo, playerOne);
    var points = EloCalculator.PointsExchanged(winner.Value, loser.Value);

    winner.Value += points;
    loser.Value -= points;
    winner.MatchesPlayed++;
    loser.MatchesPlayed++;
    winner.Wins++;

    match.PlayerOneRatingChange = playerOneWon ? points : -points;
    match.PlayerTwoRatingChange = playerOneWon ? -points : points;
  }

  // Works every rating for a game out again from scratch by replaying its finished
  // matches in the order they were played. Used after a result is corrected, because
  // a change early on affects every rating calculated after it.
  //   matches: every finished match of the game (byes are skipped)
  //   ratings: the game's existing ratings, by player id; missing players are created with createRating
  public static void Replay(IEnumerable<Match> matches, IDictionary<int, Rating> ratings, Func<int, Rating> createRating)
  {
    foreach (var rating in ratings.Values)
    {
      rating.Reset();
    }

    var inOrder = matches
      .Where(match => !match.IsBye && match.WinnerEntry is not null)
      .OrderBy(match => match.FinishedAt)
      .ThenBy(match => match.Id);

    foreach (var match in inOrder)
    {
      var one = GetOrCreate(match.PlayerOneEntry!.PlayerId);
      var two = GetOrCreate(match.PlayerTwoEntry!.PlayerId);
      Apply(match, one, two);
    }

    Rating GetOrCreate(int playerId)
    {
      if (!ratings.TryGetValue(playerId, out var rating))
      {
        rating = createRating(playerId);
        ratings[playerId] = rating;
      }

      return rating;
    }
  }
}
