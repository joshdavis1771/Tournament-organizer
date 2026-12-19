namespace BracketNight.Core.Enums;

public enum MatchStatus
{
  // At least one player isn't known yet (they're still playing an earlier match)
  Waiting,

  // Both players are known and the match can be played
  Ready,

  // A winner has been decided (including byes)
  Finished
}
