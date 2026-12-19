using BracketNight.Core.Enums;

namespace BracketNight.Core.Entities;

public class Match
{
  public int Id { get; set; }
  public int TournamentId { get; set; }
  public Tournament Tournament { get; set; } = null!;

  // Round 1 is the first round; the final is the last round.
  // Position counts from 1 within a round, top of the bracket first.
  public int Round { get; set; }
  public int Position { get; set; }

  // PlayerOne is always the higher seed in round 1. A missing PlayerTwo in round 1 is a bye.
  // Later rounds fill in as earlier matches finish.
  public int? PlayerOneEntryId { get; set; }
  public Entry? PlayerOneEntry { get; set; }
  public int? PlayerTwoEntryId { get; set; }
  public Entry? PlayerTwoEntry { get; set; }

  public int? ScoreOne { get; set; }
  public int? ScoreTwo { get; set; }
  public int? WinnerEntryId { get; set; }
  public Entry? WinnerEntry { get; set; }

  // Where the winner goes next. Null for the final.
  public int? NextMatchId { get; set; }
  public Match? NextMatch { get; set; }

  public bool IsBye { get; set; }
  public MatchStatus Status { get; set; } = MatchStatus.Waiting;
  public DateTime? FinishedAt { get; set; }

  // How much each player's rating moved because of this match
  public int? PlayerOneRatingChange { get; set; }
  public int? PlayerTwoRatingChange { get; set; }

  // When a player (not the organiser) reports a score, it's held here until their
  // opponent reports the same score. If they disagree, the match is disputed and
  // the organiser settles it by reporting the result themselves.
  public int? ClaimedScoreOne { get; set; }
  public int? ClaimedScoreTwo { get; set; }
  public int? ClaimedByEntryId { get; set; }
  public Entry? ClaimedByEntry { get; set; }
  public bool IsDisputed { get; set; }

  // Matches at odd positions feed the top slot of the next match, even positions the bottom slot
  public bool FeedsPlayerOneSlot => Position % 2 == 1;

  public bool HasBothPlayers => PlayerOneEntry is not null && PlayerTwoEntry is not null;

  public bool Involves(Entry entry) => PlayerOneEntry == entry || PlayerTwoEntry == entry;
}
