using BracketNight.Api.Dtos;
using BracketNight.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace BracketNight.Api.Controllers;

[ApiController]
[Route("api/matches")]
public class MatchesController(MatchService matchService) : ControllerBase
{
  // Report a score. The winner moves on, and both players' ratings update.
  // Returns the whole tournament so the bracket can be redrawn.
  [HttpPost("{id:int}/result")]
  public async Task<ActionResult<TournamentDetailResponse>> Report(int id, MatchResultRequest request)
  {
    var tournament = await matchService.ReportAsync(id, request.ScoreOne, request.ScoreTwo);
    return tournament.ToDetailResponse();
  }

  // Correct a result. If the winner changes, later matches they played are undone.
  [HttpPut("{id:int}/result")]
  public async Task<ActionResult<TournamentDetailResponse>> Correct(int id, MatchResultRequest request)
  {
    var tournament = await matchService.CorrectAsync(id, request.ScoreOne, request.ScoreTwo);
    return tournament.ToDetailResponse();
  }
}
