using BracketNight.Core.Enums;

namespace BracketNight.Api.Dtos;

public record CreateTournamentRequest(string Name, int GameId, DateTime StartsAt, int MaxPlayers);

public record UpdateTournamentRequest(string Name, DateTime StartsAt, int MaxPlayers);

// TODO Stage 6: the player comes from the signed-in user instead of the request
public record JoinTournamentRequest(string JoinCode, int PlayerId);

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
  string JoinCode,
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
  string JoinCode,
  TournamentStatus Status,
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
  int? PlayerTwoRatingChange);

public record MatchPlayerResponse(int EntryId, int PlayerId, string GamerTag, int? Seed);
