using BracketNight.Core.Brackets;
using BracketNight.Core.Entities;
using BracketNight.Core.Ratings;

namespace BracketNight.Core.Tests.Ratings;

public class RatingCalculatorTests
{
  private static Rating NewRating(int playerId, int value = Rating.StartingValue) =>
    new() { PlayerId = playerId, GameId = 1, Value = value };

  [Fact]
  public void Apply_MovesPointsFromLoserToWinner()
  {
    var t = TestData.StartedTournament(2);
    MatchProgression.Report(t, t.Final!, 0, 2, TestData.Start);
    var one = NewRating(1);
    var two = NewRating(2);

    RatingCalculator.Apply(t.Final!, one, two);

    Assert.Equal(984, one.Value);
    Assert.Equal(1016, two.Value);
    Assert.Equal(-16, t.Final!.PlayerOneRatingChange);
    Assert.Equal(16, t.Final!.PlayerTwoRatingChange);
    Assert.Equal((1, 0), (one.MatchesPlayed, one.Wins));
    Assert.Equal((1, 1), (two.MatchesPlayed, two.Wins));
  }

  [Fact]
  public void Apply_RefusesAMatchWithoutAResult()
  {
    var t = TestData.StartedTournament(2);

    Assert.Throws<InvalidOperationException>(() => RatingCalculator.Apply(t.Final!, NewRating(1), NewRating(2)));
  }

  [Fact]
  public void Replay_MatchesApplyingEachResultAsItCameIn()
  {
    var t = TestData.StartedTournament(4);
    var live = new Dictionary<int, Rating>();
    Rating Live(int id) => live.TryGetValue(id, out var r) ? r : live[id] = NewRating(id);

    void Play(int round, int position, int scoreOne, int scoreTwo, int minutes)
    {
      var match = t.MatchAt(round, position);
      MatchProgression.Report(t, match, scoreOne, scoreTwo, TestData.Start.AddMinutes(minutes));
      RatingCalculator.Apply(match, Live(match.PlayerOneEntry!.PlayerId), Live(match.PlayerTwoEntry!.PlayerId));
    }

    Play(1, 1, 0, 2, 10);   // P4 upsets P1
    Play(1, 2, 2, 1, 20);   // P2 beats P3
    Play(2, 1, 2, 0, 30);   // P4 beats P2

    var replayed = new Dictionary<int, Rating>();
    RatingCalculator.Replay(t.Matches, replayed, id => NewRating(id));

    Assert.Equal(live.Keys.Order(), replayed.Keys.Order());
    foreach (var (playerId, rating) in live)
    {
      Assert.Equal(rating.Value, replayed[playerId].Value);
      Assert.Equal(rating.Wins, replayed[playerId].Wins);
    }
  }

  [Fact]
  public void Replay_ResetsExistingRatingsBeforeReplaying()
  {
    var t = TestData.StartedTournament(2);
    MatchProgression.Report(t, t.Final!, 2, 0, TestData.Start);
    var ratings = new Dictionary<int, Rating> { [1] = NewRating(1, 1500), [2] = NewRating(2, 700), [3] = NewRating(3, 1200) };

    RatingCalculator.Replay(t.Matches, ratings, id => NewRating(id));

    Assert.Equal(1016, ratings[1].Value);
    Assert.Equal(984, ratings[2].Value);

    // Player 3 has no matches left, so goes back to the start
    Assert.Equal((Rating.StartingValue, 0), (ratings[3].Value, ratings[3].MatchesPlayed));
  }

  [Fact]
  public void Replay_ReflectsACorrectedResult()
  {
    var t = TestData.StartedTournament(2);
    MatchProgression.Report(t, t.Final!, 2, 0, TestData.Start);
    MatchProgression.Correct(t, t.Final!, 0, 2);
    var ratings = new Dictionary<int, Rating>();

    RatingCalculator.Replay(t.Matches, ratings, id => NewRating(id));

    Assert.Equal(984, ratings[1].Value);
    Assert.Equal(1016, ratings[2].Value);
  }

  [Fact]
  public void Replay_SkipsByes()
  {
    var t = TestData.StartedTournament(3);
    var ratings = new Dictionary<int, Rating>();

    RatingCalculator.Replay(t.Matches, ratings, id => NewRating(id));

    Assert.Empty(ratings);
  }
}
