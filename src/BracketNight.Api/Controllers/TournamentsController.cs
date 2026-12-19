using BracketNight.Api.Dtos;
using BracketNight.Core.Interfaces;
using BracketNight.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace BracketNight.Api.Controllers;

// Reads go straight to the repository. Changes go through TournamentService,
// which applies the rules; a broken rule becomes a ProblemDetails response.
[ApiController]
[Route("api/tournaments")]
public class TournamentsController(ITournamentRepository tournaments, TournamentService tournamentService) : ControllerBase
{
  // TODO Stage 6: replace with the signed-in user's Id
  private const string DevUserId = "dev-user";

  [HttpGet]
  public async Task<ActionResult<IEnumerable<TournamentResponse>>> GetAll()
  {
    var all = await tournaments.GetAllAsync();
    return Ok(all.Select(tournament => tournament.ToResponse()));
  }

  [HttpGet("{id:int}")]
  public async Task<ActionResult<TournamentDetailResponse>> GetById(int id)
  {
    var tournament = await tournaments.GetByIdAsync(id);
    if (tournament is null)
    {
      return NotFound();
    }

    return tournament.ToDetailResponse();
  }

  [HttpPost]
  public async Task<ActionResult<TournamentDetailResponse>> Create(CreateTournamentRequest request)
  {
    var tournament = await tournamentService.CreateAsync(
      DevUserId, request.GameId, request.Name.Trim(), request.StartsAt, request.MaxPlayers);

    return CreatedAtAction(nameof(GetById), new { id = tournament.Id }, tournament.ToDetailResponse());
  }

  [HttpPut("{id:int}")]
  public async Task<IActionResult> Update(int id, UpdateTournamentRequest request)
  {
    await tournamentService.UpdateAsync(id, request.Name.Trim(), request.StartsAt, request.MaxPlayers);
    return NoContent();
  }

  [HttpDelete("{id:int}")]
  public async Task<IActionResult> Delete(int id)
  {
    await tournamentService.DeleteAsync(id);
    return NoContent();
  }

  [HttpPost("join")]
  public async Task<ActionResult<TournamentDetailResponse>> Join(JoinTournamentRequest request)
  {
    var tournament = await tournamentService.JoinAsync(request.JoinCode, request.PlayerId);
    return tournament.ToDetailResponse();
  }

  [HttpDelete("{id:int}/entries/{entryId:int}")]
  public async Task<IActionResult> RemoveEntry(int id, int entryId)
  {
    await tournamentService.RemoveEntryAsync(id, entryId);
    return NoContent();
  }

  // Closes sign-ups, seeds players and builds the bracket
  [HttpPost("{id:int}/start")]
  public async Task<ActionResult<TournamentDetailResponse>> Start(int id)
  {
    var tournament = await tournamentService.StartAsync(id);
    return tournament.ToDetailResponse();
  }
}
