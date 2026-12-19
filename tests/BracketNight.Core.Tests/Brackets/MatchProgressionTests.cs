using BracketNight.Core.Brackets;
using BracketNight.Core.Enums;
using BracketNight.Core.Exceptions;

namespace BracketNight.Core.Tests.Brackets;

// Brackets below use the default ratings, so seed N is player N. With 4 players:
//   Semi-finals: (1,1) P1 v P4, (1,2) P2 v P3   ->   Final: (2,1)
public class MatchProgressionTests
{
  private static readonly DateTime Now = TestData.Start.AddHours(1);

  [Fact]
  public void Report_RecordsTheScoreAndWinner()
  {
    var t = TestData.StartedTournament(4);
    var semi = t.MatchAt(1, 1);

    MatchProgression.Report(t, semi, 1, 2, Now);

    Assert.Equal(MatchStatus.Finished, semi.Status);
    Assert.Equal((1, 2), (semi.ScoreOne, semi.ScoreTwo));
    Assert.Same(t.EntryForPlayer(4), semi.WinnerEntry);
    Assert.Equal(Now, semi.FinishedAt);
  }

  [Fact]
  public void Report_MovesTheWinnerIntoTheNextMatch()
  {
    var t = TestData.StartedTournament(4);
    var final = t.MatchAt(2, 1);

    MatchProgression.Report(t, t.MatchAt(1, 1), 2, 0, Now);
    Assert.Same(t.EntryForPlayer(1), final.PlayerOneEntry);
    Assert.Equal(MatchStatus.Waiting, final.Status);

    MatchProgression.Report(t, t.MatchAt(1, 2), 0, 2, Now);
    Assert.Same(t.EntryForPlayer(3), final.PlayerTwoEntry);
    Assert.Equal(MatchStatus.Ready, final.Status);
  }

  [Fact]
  public void Report_FinishesTheTournamentWithTheFinal()
  {
    var t = TestData.StartedTournament(2);

    MatchProgression.Report(t, t.Final!, 3, 1, Now);

    Assert.Equal(TournamentStatus.Finished, t.Status);
  }

  [Fact]
  public void Report_KeepsTheTournamentGoingUntilTheFinal()
  {
    var t = TestData.StartedTournament(4);

    MatchProgression.Report(t, t.MatchAt(1, 1), 2, 0, Now);

    Assert.Equal(TournamentStatus.InProgress, t.Status);
  }

  [Fact]
  public void Report_RejectsADraw()
  {
    var t = TestData.StartedTournament(2);

    var ex = Assert.Throws<RuleViolationException>(() => MatchProgression.Report(t, t.Final!, 1, 1, Now));
    Assert.Contains("draw", ex.Message);
    Assert.Equal(MatchStatus.Ready, t.Final!.Status);
  }

  [Fact]
  public void Report_RejectsANegativeScore()
  {
    var t = TestData.StartedTournament(2);

    Assert.Throws<RuleViolationException>(() => MatchProgression.Report(t, t.Final!, -1, 2, Now));
  }

  [Fact]
  public void Report_NeedsBothPlayers()
  {
    var t = TestData.StartedTournament(4);

    Assert.Throws<ConflictException>(() => MatchProgression.Report(t, t.MatchAt(2, 1), 1, 0, Now));
  }

  [Fact]
  public void Report_CantReportTwice()
  {
    var t = TestData.StartedTournament(4);
    MatchProgression.Report(t, t.MatchAt(1, 1), 1, 0, Now);

    Assert.Throws<ConflictException>(() => MatchProgression.Report(t, t.MatchAt(1, 1), 0, 1, Now));
  }

  [Fact]
  public void Report_ByeWinnersPlayInRoundTwo()
  {
    // 3 players: seed 1 has a bye into the final and meets the winner of 2 v 3
    var t = TestData.StartedTournament(3);
    var final = t.MatchAt(2, 1);
    Assert.Same(t.EntryForPlayer(1), final.PlayerOneEntry);

    MatchProgression.Report(t, t.MatchAt(1, 2), 2, 1, Now);

    Assert.Same(t.EntryForPlayer(2), final.PlayerTwoEntry);
    Assert.Equal(MatchStatus.Ready, final.Status);
  }

  [Fact]
  public void Correct_WithTheSameWinner_OnlyChangesTheScore()
  {
    var t = TestData.StartedTournament(4);
    MatchProgression.Report(t, t.MatchAt(1, 1), 2, 0, Now);
    MatchProgression.Report(t, t.MatchAt(1, 2), 2, 0, Now);
    MatchProgression.Report(t, t.MatchAt(2, 1), 2, 1, Now);

    var undone = MatchProgression.Correct(t, t.MatchAt(1, 1), 3, 1);

    Assert.Empty(undone);
    Assert.Equal((3, 1), (t.MatchAt(1, 1).ScoreOne, t.MatchAt(1, 1).ScoreTwo));
    Assert.Equal(MatchStatus.Finished, t.MatchAt(2, 1).Status);
    Assert.Equal(TournamentStatus.Finished, t.Status);
  }

  [Fact]
  public void Correct_WithANewWinner_UndoesTheMatchesAfterIt()
  {
    var t = TestData.StartedTournament(4);
    MatchProgression.Report(t, t.MatchAt(1, 1), 2, 0, Now);   // P1 beats P4
    MatchProgression.Report(t, t.MatchAt(1, 2), 2, 0, Now);   // P2 beats P3
    MatchProgression.Report(t, t.MatchAt(2, 1), 2, 1, Now);   // P1 wins the final

    var undone = MatchProgression.Correct(t, t.MatchAt(1, 1), 0, 2);   // actually P4 won

    var final = t.MatchAt(2, 1);
    Assert.Equal([final], undone);
    Assert.Same(t.EntryForPlayer(4), t.MatchAt(1, 1).WinnerEntry);
    Assert.Same(t.EntryForPlayer(4), final.PlayerOneEntry);
    Assert.Same(t.EntryForPlayer(2), final.PlayerTwoEntry);
    Assert.Equal(MatchStatus.Ready, final.Status);
    Assert.Null(final.WinnerEntry);
    Assert.Null(final.ScoreOne);
    Assert.Null(final.FinishedAt);
    Assert.Equal(TournamentStatus.InProgress, t.Status);
  }

  [Fact]
  public void Correct_UndoesEveryLaterRoundTheOldWinnerReached()
  {
    var t = TestData.StartedTournament(8);
    // Quarter-finals: 1v8, 4v5, 2v7, 3v6. Top seeds win everything.
    MatchProgression.Report(t, t.MatchAt(1, 1), 2, 0, Now);
    MatchProgression.Report(t, t.MatchAt(1, 2), 2, 0, Now);
    MatchProgression.Report(t, t.MatchAt(1, 3), 2, 0, Now);
    MatchProgression.Report(t, t.MatchAt(1, 4), 2, 0, Now);
    MatchProgression.Report(t, t.MatchAt(2, 1), 2, 0, Now);   // P1 beats P4
    MatchProgression.Report(t, t.MatchAt(2, 2), 2, 0, Now);   // P2 beats P3
    MatchProgression.Report(t, t.MatchAt(3, 1), 2, 0, Now);   // P1 wins

    var undone = MatchProgression.Correct(t, t.MatchAt(1, 1), 0, 2);   // P8 beat P1

    Assert.Equal(2, undone.Count);
    var semi = t.MatchAt(2, 1);
    Assert.Same(t.EntryForPlayer(8), semi.PlayerOneEntry);
    Assert.Same(t.EntryForPlayer(4), semi.PlayerTwoEntry);
    Assert.Equal(MatchStatus.Ready, semi.Status);

    // The other semi-final stands, so P2 is still waiting in the final
    var final = t.MatchAt(3, 1);
    Assert.Null(final.PlayerOneEntry);
    Assert.Same(t.EntryForPlayer(2), final.PlayerTwoEntry);
    Assert.Equal(MatchStatus.Waiting, final.Status);
    Assert.Equal(MatchStatus.Finished, t.MatchAt(2, 2).Status);
  }

  [Fact]
  public void Correct_TheFinal_KeepsTheTournamentFinished()
  {
    var t = TestData.StartedTournament(2);
    MatchProgression.Report(t, t.Final!, 2, 0, Now);

    var undone = MatchProgression.Correct(t, t.Final!, 0, 2);

    Assert.Empty(undone);
    Assert.Same(t.EntryForPlayer(2), t.Final!.WinnerEntry);
    Assert.Equal(TournamentStatus.Finished, t.Status);
  }

  [Fact]
  public void Correct_OnlyWorksOnFinishedMatches()
  {
    var t = TestData.StartedTournament(4);

    Assert.Throws<ConflictException>(() => MatchProgression.Correct(t, t.MatchAt(1, 1), 2, 0));
  }

  [Fact]
  public void Correct_RefusesAByeOrADraw()
  {
    var t = TestData.StartedTournament(3);
    var bye = t.MatchAt(1, 1);
    MatchProgression.Report(t, t.MatchAt(1, 2), 2, 0, Now);

    Assert.Throws<ConflictException>(() => MatchProgression.Correct(t, bye, 0, 1));
    Assert.Throws<RuleViolationException>(() => MatchProgression.Correct(t, t.MatchAt(1, 2), 1, 1));
  }
}
