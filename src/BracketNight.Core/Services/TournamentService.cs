using BracketNight.Core.Entities;
using BracketNight.Core.Enums;
using BracketNight.Core.Exceptions;
using BracketNight.Core.Interfaces;

namespace BracketNight.Core.Services;

// Applies the tournament rules and saves each change in one transaction.
// Controllers call this for anything that changes a tournament. userId is the
// signed-in user's account id; organiser-only actions check it.
public class TournamentService(
  ITournamentRepository tournaments,
  IGameRepository games,
  IPlayerRepository players,
  IRatingRepository ratings,
  IUnitOfWork unitOfWork,
  TimeProvider clock)
{
  private const int JoinCodeAttempts = 10;

  public async Task<Tournament> CreateAsync(string userId, int gameId, string name, DateTime startsAt, int maxPlayers)
  {
    var game = await games.GetByIdAsync(gameId)
      ?? throw new RuleViolationException($"Game {gameId} doesn't exist.");

    var tournament = new Tournament
    {
      GameId = game.Id,
      Game = game,
      OrganiserId = userId,
      Format = TournamentFormat.SingleElimination,
      Status = TournamentStatus.Open,
      JoinCode = await GenerateUniqueJoinCodeAsync()
    };
    tournament.UpdateDetails(name, ToUtc(startsAt), maxPlayers);

    tournaments.Add(tournament);
    await unitOfWork.SaveChangesAsync();
    return tournament;
  }

  public async Task<Tournament> UpdateAsync(int tournamentId, string userId, string name, DateTime startsAt, int maxPlayers)
  {
    var tournament = await GetAsync(tournamentId);
    tournament.EnsureOrganiser(userId, "change this tournament");
    tournament.UpdateDetails(name, ToUtc(startsAt), maxPlayers);
    await unitOfWork.SaveChangesAsync();
    return tournament;
  }

  public async Task DeleteAsync(int tournamentId, string userId)
  {
    var tournament = await GetAsync(tournamentId);
    tournament.EnsureOrganiser(userId, "delete this tournament");
    if (tournament.Status != TournamentStatus.Open)
    {
      throw new ConflictException("A tournament can only be deleted before it starts.");
    }

    tournaments.Remove(tournament);
    await unitOfWork.SaveChangesAsync();
  }

  public async Task<Tournament> JoinAsync(string joinCode, string userId)
  {
    var tournament = await tournaments.GetByJoinCodeAsync(joinCode.Trim().ToUpperInvariant())
      ?? throw new NotFoundException("No tournament has that join code.");

    var player = await players.GetByUserIdAsync(userId)
      ?? throw new NotFoundException("Your account doesn't have a player profile.");

    tournament.AddEntry(player, clock.GetUtcNow().UtcDateTime);
    await unitOfWork.SaveChangesAsync();
    return tournament;
  }

  public async Task RemoveEntryAsync(int tournamentId, int entryId, string userId)
  {
    var tournament = await GetAsync(tournamentId);
    tournament.EnsureOrganiser(userId, "remove players");
    tournament.RemoveEntry(entryId);
    await unitOfWork.SaveChangesAsync();
  }

  // Closes sign-ups, seeds the players and builds the bracket
  public async Task<Tournament> StartAsync(int tournamentId, string userId)
  {
    var tournament = await GetAsync(tournamentId);
    tournament.EnsureOrganiser(userId, "start this tournament");

    // Seed by each player's rating in this tournament's game
    var playerRatings = await ratings.GetForPlayersAsync(tournament.GameId, tournament.Entries.Select(e => e.PlayerId));
    tournament.Start(playerRatings.ToDictionary(r => r.PlayerId, r => r.Value));

    await unitOfWork.SaveChangesAsync();
    return tournament;
  }

  private async Task<Tournament> GetAsync(int tournamentId) =>
    await tournaments.GetByIdAsync(tournamentId)
      ?? throw new NotFoundException($"Tournament {tournamentId} doesn't exist.");

  private async Task<string> GenerateUniqueJoinCodeAsync()
  {
    // 31^6 is about 887 million codes, so a clash is very unlikely, but check anyway
    for (var attempt = 0; attempt < JoinCodeAttempts; attempt++)
    {
      var code = JoinCodeGenerator.Generate();
      if (!await tournaments.JoinCodeExistsAsync(code))
      {
        return code;
      }
    }

    throw new InvalidOperationException("Couldn't generate a unique join code.");
  }

  private static DateTime ToUtc(DateTime value) => value.Kind switch
  {
    DateTimeKind.Utc => value,
    DateTimeKind.Local => value.ToUniversalTime(),
    _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
  };
}
