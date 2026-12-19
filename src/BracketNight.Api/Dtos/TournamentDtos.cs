 using BracketNight.Core.Enums;
namespace BracketNight.Api.Dtos;

public record CreateTournamentRequest(string Name, int GameId, DateTime StartsAt, int MaxPlayers);
public record UpdateTournamentRequest(string Name, DateTime StartsAt, int MaxPlayers);

// The player joining is the signed-in user
public record JoinTournamentRequest(string JoinCode);

// Used in lists
public record TournamentResponse(
  int Id,
  int GameId,
  string GameName,
  string Name,
  DateTime StartsAt,
  TournamentFormat Format,
  int MaxPlayers,
  int PlayerCount,
  TournamentStatus Status);

// A single tournament with everyone who has joined and, once it starts, the bracket
public record TournamentDetailResponse(
  int Id,
  int GameId,
  string GameName,
  string Name,
  DateTime StartsAt,
  TournamentFormat Format,
  int MaxPlayers,
  string? JoinCode,          // only sent to the organiser and players who have joined
  TournamentStatus Status,
  bool IsOrganiser,          // true when the signed-in user runs this tournament
  int? MyEntryId,            // the signed-in user's entry, if they've joined
  IReadOnlyList<EntryResponse> Entries,
  IReadOnlyList<RoundResponse> Rounds);

public record EntryResponse(int Id, int PlayerId, string GamerTag, int? Seed);

public record RoundResponse(int Round, string Name, IReadOnlyList<MatchResponse> Matches);

public record MatchResponse(
  int Id,
  int Round,
  int Position,
  MatchPlayerResponse? PlayerOne,
  MatchPlayerResponse? PlayerTwo,
  int? ScoreOne,
  int? ScoreTwo,
  int? WinnerEntryId,
  int? NextMatchId,
  bool IsBye,
  MatchStatus Status,
  int? PlayerOneRatingChange,
  int? PlayerTwoRatingChange,
  int? ClaimedScoreOne,      // a score one player has reported, waiting for the other to agree
  int? ClaimedScoreTwo,
  int? ClaimedByEntryId,
  bool IsDisputed);          // the players reported different scores; the organiser decides

public record MatchPlayerResponse(int EntryId, int PlayerId, string GamerTag, int? Seed);