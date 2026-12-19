namespace BracketNight.Core.Enums;

public enum ReportOutcome
{
  // The result is in: the organiser reported it, or both players agreed
  Recorded,

  // One player reported; waiting for their opponent to confirm the same score
  AwaitingOpponent,

  // The two players reported different scores; the organiser has to settle it
  Disputed
}
