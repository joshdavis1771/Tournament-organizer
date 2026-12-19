using BracketNight.Core.Brackets;
using BracketNight.Core.Entities;

namespace BracketNight.Api.Dtos;

public static class Mappings
{
  public static GameResponse ToResponse(this Game game) =>
    new(game.Id, game.Name);

  public static PlayerResponse ToResponse(this Player player) =>
    new(player.Id, player.GamerTag);

  public static TournamentResponse ToResponse(this Tournament t) =>
    new(t.Id, t.GameId, t.Game?.Name ?? "", t.Name, t.StartsAt, t.Format, t.MaxPlayers,
      t.Entries.Count, t.Status);

  // userId is the signed-in user, or null for someone who isn't signed in
  public static TournamentDetailResponse ToDetailResponse(this Tournament t, string? userId)
  {
    var isOrganiser = userId is not null && t.IsOrganisedBy(userId);
    var myEntry = userId is null ? null : t.EntryForUser(userId);

    return new(t.Id, t.GameId, t.Game?.Name ?? "", t.Name, t.StartsAt, t.Format, t.MaxPlayers,
      isOrganiser || myEntry is not null ? t.JoinCode : null,
      t.Status,
      isOrganiser,
      myEntry?.Id,
      t.Entries
        .OrderBy(entry => entry.Seed ?? int.MaxValue)
        .ThenBy(entry => entry.JoinedAt)
        .Select(entry => entry.ToResponse())
        .ToList(),
      t.ToRounds());
  }

  public static EntryResponse ToResponse(this Entry entry) =>
    new(entry.Id, entry.PlayerId, entry.Player.GamerTag, entry.Seed);

  public static MatchResponse ToResponse(this Match m) =>
    new(m.Id, m.Round, m.Position,
      m.PlayerOneEntry?.ToMatchPlayer(), m.PlayerTwoEntry?.ToMatchPlayer(),
      m.ScoreOne, m.ScoreTwo,
      m.WinnerEntry?.Id,
      m.NextMatch?.Id ?? m.NextMatchId,
      m.IsBye, m.Status,
      m.PlayerOneRatingChange, m.PlayerTwoRatingChange,
      m.ClaimedScoreOne, m.ClaimedScoreTwo,
      m.ClaimedByEntry?.Id ?? m.ClaimedByEntryId,
      m.IsDisputed);

  private static IReadOnlyList<RoundResponse> ToRounds(this Tournament t)
  {
    var totalRounds = t.RoundCount;
    return t.Matches
      .GroupBy(match => match.Round)
      .OrderBy(round => round.Key)
      .Select(round => new RoundResponse(
        round.Key,
        BracketBuilder.RoundName(round.Key, totalRounds),
        round.OrderBy(match => match.Position).Select(match => match.ToResponse()).ToList()))
      .ToList();
  }

  private static MatchPlayerResponse ToMatchPlayer(this Entry entry) =>
    new(entry.Id, entry.PlayerId, entry.Player.GamerTag, entry.Seed);
}
