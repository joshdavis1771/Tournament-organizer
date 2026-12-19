using BracketNight.Core.Brackets;
using BracketNight.Core.Entities;
using BracketNight.Core.Enums;
using BracketNight.Core.Exceptions;
using BracketNight.Core.Interfaces;
using BracketNight.Core.Ratings;

namespace BracketNight.Core.Services;

// Reports and corrects match results, keeping the bracket and the ratings in step.
// Each call saves everything in one transaction.
public class MatchService(
  ITournamentRepository tournaments,
  IMatchRepository matches,
  IRatingRepository ratings,
  IUnitOfWork unitOfWork,
  TimeProvider clock)
{
  // The organiser's report is final. A player's report waits for their opponent to
  // agree (see MatchProgression.Claim). Anyone else gets a 403.
  public async Task<(Tournament Tournament, ReportOutcome Outcome)> ReportAsync(int matchId, string userId, int scoreOne, int scoreTwo)
  {
    var (tournament, match) = await LoadAsync(matchId);
    var now = clock.GetUtcNow().UtcDateTime;

    ReportOutcome outcome;
    if (tournament.IsOrganisedBy(userId))
    {
      MatchProgression.Report(tournament, match, scoreOne, scoreTwo, now);
      outcome = ReportOutcome.Recorded;
    }
    else
    {
      var reporter = tournament.EntryForUser(userId)
        ?? throw new ForbiddenException("Only the two players or the organiser can report this match.");
      outcome = MatchProgression.Claim(tournament, match, reporter, scoreOne, scoreTwo, now);
    }

    if (outcome == ReportOutcome.Recorded)
    {
      await UpdateRatingsAsync(tournament, match);
    }

    await unitOfWork.SaveChangesAsync();
    return (tournament, outcome);
  }

  public async Task<Tournament> CorrectAsync(int matchId, string userId, int scoreOne, int scoreTwo)
  {
    var (tournament, match) = await LoadAsync(matchId);
    tournament.EnsureOrganiser(userId, "change a result");
    var winnerBefore = match.WinnerEntry;

    MatchProgression.Correct(tournament, match, scoreOne, scoreTwo);

    // A new winner changes this match's rating swing, and the matches that were undone
    // no longer count, so replay every match of this game in order
    if (match.WinnerEntry != winnerBefore)
    {
      await ReplayRatingsAsync(tournament);
    }

    await unitOfWork.SaveChangesAsync();
    return tournament;
  }

  private async Task<(Tournament, Match)> LoadAsync(int matchId)
  {
    var tournamentId = await matches.GetTournamentIdAsync(matchId)
      ?? throw new NotFoundException($"Match {matchId} doesn't exist.");

    var tournament = await tournaments.GetByIdAsync(tournamentId)
      ?? throw new NotFoundException($"Tournament {tournamentId} doesn't exist.");

    return (tournament, tournament.Matches.Single(m => m.Id == matchId));
  }

  private async Task UpdateRatingsAsync(Tournament tournament, Match match)
  {
    var playerOneId = match.PlayerOneEntry!.PlayerId;
    var playerTwoId = match.PlayerTwoEntry!.PlayerId;
    var existing = await ratings.GetForPlayersAsync(tournament.GameId, [playerOneId, playerTwoId]);

    var one = existing.SingleOrDefault(r => r.PlayerId == playerOneId) ?? NewRating(playerOneId, tournament.GameId);
    var two = existing.SingleOrDefault(r => r.PlayerId == playerTwoId) ?? NewRating(playerTwoId, tournament.GameId);
    RatingCalculator.Apply(match, one, two);
  }

  private async Task ReplayRatingsAsync(Tournament tournament)
  {
    // This tournament's matches are in memory with the correction applied; the rest come from the database
    var otherMatches = await matches.GetFinishedForGameAsync(tournament.GameId, excludingTournamentId: tournament.Id);
    var allMatches = tournament.Matches.Where(m => m.WinnerEntry is not null).Concat(otherMatches);

    var gameRatings = (await ratings.GetAllForGameAsync(tournament.GameId)).ToDictionary(r => r.PlayerId);
    RatingCalculator.Replay(allMatches, gameRatings, playerId => NewRating(playerId, tournament.GameId));
  }

  private Rating NewRating(int playerId, int gameId)
  {
    var rating = new Rating { PlayerId = playerId, GameId = gameId };
    ratings.Add(rating);
    return rating;
  }
}
