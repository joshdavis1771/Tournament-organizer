using BracketNight.Core.Brackets;
using BracketNight.Core.Enums;
using BracketNight.Core.Exceptions;

namespace BracketNight.Core.Tests.Brackets;

// A player's report only counts once their opponent sends the same score.
// With 4 players the first semi-final is P1 v P4.
public class ScoreClaimTests
{
  private static readonly DateTime Now = TestData.Start.AddHours(1);

  [Fact]
  public void FirstClaim_IsSavedButNotRecorded()
  {
    var t = TestData.StartedTournament(4);
    var semi = t.MatchAt(1, 1);
    var p1 = t.EntryForPlayer(1);

    var outcome = MatchProgression.Claim(t, semi, p1, 2, 1, Now);

    Assert.Equal(ReportOutcome.AwaitingOpponent, outcome);
    Assert.Equal((2, 1), (semi.ClaimedScoreOne, semi.ClaimedScoreTwo));
    Assert.Same(p1, semi.ClaimedByEntry);
    Assert.Equal(MatchStatus.Ready, semi.Status);
    Assert.Null(semi.WinnerEntry);
  }

  [Fact]
  public void OpponentAgreeing_RecordsTheResult()
  {
    var t = TestData.StartedTournament(4);
    var semi = t.MatchAt(1, 1);
    MatchProgression.Claim(t, semi, t.EntryForPlayer(1), 2, 1, Now);

    var outcome = MatchProgression.Claim(t, semi, t.EntryForPlayer(4), 2, 1, Now);

    Assert.Equal(ReportOutcome.Recorded, outcome);
    Assert.Equal(MatchStatus.Finished, semi.Status);
    Assert.Same(t.EntryForPlayer(1), semi.WinnerEntry);
    Assert.Null(semi.ClaimedByEntry);
  }

  [Fact]
  public void OpponentDisagreeing_MarksTheMatchDisputed()
  {
    var t = TestData.StartedTournament(4);
    var semi = t.MatchAt(1, 1);
    MatchProgression.Claim(t, semi, t.EntryForPlayer(1), 2, 1, Now);

    var outcome = MatchProgression.Claim(t, semi, t.EntryForPlayer(4), 1, 2, Now);

    Assert.Equal(ReportOutcome.Disputed, outcome);
    Assert.True(semi.IsDisputed);
    Assert.Null(semi.WinnerEntry);
  }

  [Fact]
  public void SamePlayerClaimingAgain_ReplacesTheirClaim()
  {
    var t = TestData.StartedTournament(4);
    var semi = t.MatchAt(1, 1);
    var p1 = t.EntryForPlayer(1);
    MatchProgression.Claim(t, semi, p1, 2, 1, Now);

    var outcome = MatchProgression.Claim(t, semi, p1, 3, 1, Now);

    Assert.Equal(ReportOutcome.AwaitingOpponent, outcome);
    Assert.Equal((3, 1), (semi.ClaimedScoreOne, semi.ClaimedScoreTwo));
  }

  [Fact]
  public void OrganiserReport_SettlesADispute()
  {
    var t = TestData.StartedTournament(4);
    var semi = t.MatchAt(1, 1);
    MatchProgression.Claim(t, semi, t.EntryForPlayer(1), 2, 1, Now);
    MatchProgression.Claim(t, semi, t.EntryForPlayer(4), 1, 2, Now);

    MatchProgression.Report(t, semi, 1, 2, Now);

    Assert.Same(t.EntryForPlayer(4), semi.WinnerEntry);
    Assert.False(semi.IsDisputed);
    Assert.Null(semi.ClaimedScoreOne);
  }

  [Fact]
  public void PlayerNotInTheMatch_CannotClaim()
  {
    var t = TestData.StartedTournament(4);
    var semi = t.MatchAt(1, 1);   // P1 v P4

    Assert.Throws<ForbiddenException>(() =>
      MatchProgression.Claim(t, semi, t.EntryForPlayer(2), 2, 1, Now));
  }

  [Fact]
  public void ClaimingADraw_IsRejected()
  {
    var t = TestData.StartedTournament(4);
    var semi = t.MatchAt(1, 1);

    Assert.Throws<RuleViolationException>(() =>
      MatchProgression.Claim(t, semi, t.EntryForPlayer(1), 1, 1, Now));
  }
}