using BracketNight.Core.Ratings;

namespace BracketNight.Core.Tests.Ratings;

public class EloCalculatorTests
{
  [Fact]
  public void ExpectedScore_IsEvenForEqualRatings()
  {
    Assert.Equal(0.5, EloCalculator.ExpectedScore(1000, 1000), precision: 10);
  }

  [Fact]
  public void ExpectedScore_For400PointsAhead_IsTenToOne()
  {
    Assert.Equal(10.0 / 11.0, EloCalculator.ExpectedScore(1400, 1000), precision: 10);
  }

  [Fact]
  public void ExpectedScores_AddUpToOne()
  {
    Assert.Equal(1.0, EloCalculator.ExpectedScore(1234, 987) + EloCalculator.ExpectedScore(987, 1234), precision: 10);
  }

  [Fact]
  public void PointsExchanged_IsHalfTheKFactorForEqualRatings()
  {
    Assert.Equal(16, EloCalculator.PointsExchanged(1000, 1000));
  }

  [Fact]
  public void PointsExchanged_IsBiggerForAnUpset()
  {
    var upset = EloCalculator.PointsExchanged(winnerRating: 1000, loserRating: 1200);
    var expected = EloCalculator.PointsExchanged(winnerRating: 1200, loserRating: 1000);

    Assert.Equal(24, upset);
    Assert.Equal(8, expected);
    Assert.Equal(EloCalculator.KFactor, upset + expected);
  }

  [Fact]
  public void PointsExchanged_StaysWithinTheKFactor()
  {
    Assert.InRange(EloCalculator.PointsExchanged(3000, 100), 0, EloCalculator.KFactor);
    Assert.InRange(EloCalculator.PointsExchanged(100, 3000), 0, EloCalculator.KFactor);
  }
}
