using BracketNight.Api.Auth;
using BracketNight.Api.Dtos;
using BracketNight.Core.Enums;
using BracketNight.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace BracketNight.Api.Controllers;

[ApiController]
[Route("api/matches")]
public class MatchesController(MatchService matchService) : ControllerBase
{
  // Report a score. The organiser's report is final. A player's report waits for
  // their opponent to send the same score. Returns the whole tournament so the
  // bracket can be redrawn:
  //   200 OK        the result is recorded, the winner moves on, ratings update
  //   202 Accepted  saved as a claim, waiting for the opponent to agree
  //   409 Conflict  the opponent sent a different score; the organiser has to decide
  [HttpPost("{id:int}/result")]
  public async Task<ActionResult<TournamentDetailResponse>> Report(int id, MatchResultRequest request)
  {
    var userId = User.UserId();
    var (tournament, outcome) = await matchService.ReportAsync(id, userId, request.ScoreOne, request.ScoreTwo);
    var body = tournament.ToDetailResponse(userId);

    return outcome switch
    {
      ReportOutcome.Recorded => body,
      ReportOutcome.AwaitingOpponent => Accepted(body),
      _ => Conflict(body)
    };
  }

  // Correct a result (organiser only). If the winner changes, later matches they played are undone.
  [HttpPut("{id:int}/result")]
  public async Task<ActionResult<TournamentDetailResponse>> Correct(int id, MatchResultRequest request)
  {
    var userId = User.UserId();
    var tournament = await matchService.CorrectAsync(id, userId, request.ScoreOne, request.ScoreTwo);
    return tournament.ToDetailResponse(userId);
  }
}