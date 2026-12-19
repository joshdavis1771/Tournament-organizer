using BracketNight.Core.Enums;
namespace BracketNight.Api.Dtos;
public record CreateTournamentRequest(string Name, int GameId, DateTime StartsAt, int MaxPlayers);
public record UpdateTournamentRequest(string Name, DateTime StartsAt, int MaxPlayers);
public record TournamentResponse(
  int Id,
  int GameId,
  string Name,
  DateTime StartsAt,
  TournamentFormat Format,
  int MaxPlayers,
  string JoinCode,
  TournamentStatus Status);