using BracketNight.Core.Entities;
using BracketNight.Core.Enums;
using BracketNight.Core.Exceptions;

namespace BracketNight.Core.Brackets;

// Moves players through the bracket as results come in
public static class MatchProgression
{
  // Records a score, moves the winner into their next match and finishes the
  // tournament when the final is reported
  public static void Report(Tournament tournament, Match match, int scoreOne, int scoreTwo, DateTime finishedAt)
  {
    EnsureReportable(tournament, match, scoreOne, scoreTwo);
    SetResult(match, scoreOne, scoreTwo);
    match.FinishedAt = finishedAt;
    AdvanceWinner(match);

    if (match.NextMatch is null)
    {
      tournament.Status = TournamentStatus.Finished;
    }
  }

  // A player in the match reports the score. The first report is held as a claim;
  // the result is recorded when the opponent reports the same score. If the two
  // reports differ, the match is marked disputed for the organiser to settle.
  public static ReportOutcome Claim(Tournament tournament, Match match, Entry reporter, int scoreOne, int scoreTwo, DateTime finishedAt)
  {
    EnsureReportable(tournament, match, scoreOne, scoreTwo);

    if (!match.Involves(reporter))
    {
      throw new ForbiddenException("Only the two players or the organiser can report this match.");
    }

    var opponentClaimed = match.ClaimedByEntry is not null && match.ClaimedByEntry != reporter;
    if (!opponentClaimed)
    {
      match.ClaimedScoreOne = scoreOne;
      match.ClaimedScoreTwo = scoreTwo;
      match.ClaimedByEntry = reporter;
      match.IsDisputed = false;
      return ReportOutcome.AwaitingOpponent;
    }

    if (match.ClaimedScoreOne == scoreOne && match.ClaimedScoreTwo == scoreTwo)
    {
      Report(tournament, match, scoreOne, scoreTwo, finishedAt);
      return ReportOutcome.Recorded;
    }

    match.IsDisputed = true;
    return ReportOutcome.Disputed;
  }

  // Changes the score of a finished match. If the winner changes, every later match the
  // old winner went on to play is undone, and the new winner takes their place.
  // Returns the matches that were undone.
  public static List<Match> Correct(Tournament tournament, Match match, int scoreOne, int scoreTwo)
  {
    if (tournament.Status == TournamentStatus.Open)
    {
      throw new ConflictException("This tournament hasn't started.");
    }

    if (match.IsBye)
    {
      throw new ConflictException("A bye has no result to correct.");
    }

    if (match.Status != MatchStatus.Finished)
    {
      throw new ConflictException("Only a finished match can be corrected. Report it instead.");
    }

    ValidateScore(scoreOne, scoreTwo);

    var oldWinner = match.WinnerEntry;
    var newWinner = scoreOne > scoreTwo ? match.PlayerOneEntry : match.PlayerTwoEntry;
    if (newWinner == oldWinner)
    {
      // Same winner, so nothing after this match changes
      match.ScoreOne = scoreOne;
      match.ScoreTwo = scoreTwo;
      return [];
    }

    var undone = new List<Match>();
    RemoveWinnerFromNextMatch(match, undone);
    SetResult(match, scoreOne, scoreTwo);
    AdvanceWinner(match);

    // If the final was undone, the tournament is back in progress
    if (match.NextMatch is not null)
    {
      tournament.Status = TournamentStatus.InProgress;
    }

    return undone;
  }

  // Puts the winner of a finished match into its next match, and marks the next
  // match Ready once both of its players are known
  public static void AdvanceWinner(Match match)
  {
    if (match.NextMatch is not { } next || match.WinnerEntry is null)
    {
      return;
    }

    if (match.FeedsPlayerOneSlot)
    {
      next.PlayerOneEntry = match.WinnerEntry;
    }
    else
    {
      next.PlayerTwoEntry = match.WinnerEntry;
    }

    if (next.HasBothPlayers && next.Status == MatchStatus.Waiting)
    {
      next.Status = MatchStatus.Ready;
    }
  }

  public static void ValidateScore(int scoreOne, int scoreTwo)
  {
    if (scoreOne < 0 || scoreTwo < 0)
    {
      throw new RuleViolationException("Scores can't be negative.");
    }

    if (scoreOne == scoreTwo)
    {
      throw new RuleViolationException("A match can't end in a draw. Play a decider.");
    }
  }

  private static void EnsureReportable(Tournament tournament, Match match, int scoreOne, int scoreTwo)
  {
    if (tournament.Status != TournamentStatus.InProgress)
    {
      throw new ConflictException("Results can only be reported while the tournament is in progress.");
    }

    switch (match.Status)
    {
      case MatchStatus.Waiting:
        throw new ConflictException("This match can't be reported until both players are known.");
      case MatchStatus.Finished:
        throw new ConflictException("This match already has a result. The organiser can correct it.");
    }

    ValidateScore(scoreOne, scoreTwo);
  }

  private static void SetResult(Match match, int scoreOne, int scoreTwo)
  {
    match.ScoreOne = scoreOne;
    match.ScoreTwo = scoreTwo;
    match.WinnerEntry = scoreOne > scoreTwo ? match.PlayerOneEntry : match.PlayerTwoEntry;
    match.Status = MatchStatus.Finished;
    ClearClaim(match);
  }

  private static void ClearClaim(Match match)
  {
    match.ClaimedScoreOne = null;
    match.ClaimedScoreTwo = null;
    match.ClaimedByEntry = null;
    match.IsDisputed = false;
  }

  // Takes this match's winner out of the next match. If the next match was already
  // played, its result is cleared too, and so on up the bracket.
  private static void RemoveWinnerFromNextMatch(Match match, List<Match> undone)
  {
    if (match.NextMatch is not { } next)
    {
      return;
    }

    if (next.Status == MatchStatus.Finished)
    {
      RemoveWinnerFromNextMatch(next, undone);
      ClearResult(next);
      undone.Add(next);
    }

    if (match.FeedsPlayerOneSlot)
    {
      next.PlayerOneEntry = null;
    }
    else
    {
      next.PlayerTwoEntry = null;
    }

    next.Status = MatchStatus.Waiting;
  }

  private static void ClearResult(Match match)
  {
    match.ScoreOne = null;
    match.ScoreTwo = null;
    match.WinnerEntry = null;
    match.FinishedAt = null;
    match.PlayerOneRatingChange = null;
    match.PlayerTwoRatingChange = null;
    ClearClaim(match);
  }
}
