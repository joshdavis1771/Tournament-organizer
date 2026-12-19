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

// A single tournament with everyone who has joined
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
  IReadOnlyList<EntryResponse> Entries);

public record EntryResponse(int Id, int PlayerId, string GamerTag, int? Seed);
