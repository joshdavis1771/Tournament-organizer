using BracketNight.Api.Auth;
using BracketNight.Api.Dtos;
using BracketNight.Core.Interfaces;
using BracketNight.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BracketNight.Api.Controllers;

// Reads go straight to the repository. Changes go through TournamentService,
// which applies the rules; a broken rule becomes a ProblemDetails response.
// Anyone can look at tournaments. Everything else needs a signed-in user,
// and the service checks which of those are organiser-only.
[ApiController]
[Route("api/tournaments")]
public class TournamentsController(ITournamentRepository tournaments, TournamentService tournamentService) : ControllerBase
{
  [HttpGet]
  [AllowAnonymous]
  public async Task<ActionResult<IEnumerable<TournamentResponse>>> GetAll()
  {
    var all = await tournaments.GetAllAsync();
    return Ok(all.Select(tournament => tournament.ToResponse()));
  }

  [HttpGet("{id:int}")]
  [AllowAnonymous]
  public async Task<ActionResult<TournamentDetailResponse>> GetById(int id)
  {
    var tournament = await tournaments.GetByIdAsync(id);
    if (tournament is null)
    {
      return NotFound();
    }

    return tournament.ToDetailResponse(User.UserIdOrNull());
  }

  [HttpPost]
  public async Task<ActionResult<TournamentDetailResponse>> Create(CreateTournamentRequest request)
  {
    var userId = User.UserId();
    var tournament = await tournamentService.CreateAsync(
      userId, request.GameId, request.Name.Trim(), request.StartsAt, request.MaxPlayers);

    return CreatedAtAction(nameof(GetById), new { id = tournament.Id }, tournament.ToDetailResponse(userId));
  }

  [HttpPut("{id:int}")]
  public async Task<IActionResult> Update(int id, UpdateTournamentRequest request)
  {
    await tournamentService.UpdateAsync(id, User.UserId(), request.Name.Trim(), request.StartsAt, request.MaxPlayers);
    return NoContent();
  }

  [HttpDelete("{id:int}")]
  public async Task<IActionResult> Delete(int id)
  {
    await tournamentService.DeleteAsync(id, User.UserId());
    return NoContent();
  }

  // The signed-in user joins with the code the organiser shared
  [HttpPost("join")]
  public async Task<ActionResult<TournamentDetailResponse>> Join(JoinTournamentRequest request)
  {
    var userId = User.UserId();
    var tournament = await tournamentService.JoinAsync(request.JoinCode, userId);
    return tournament.ToDetailResponse(userId);
  }

  [HttpDelete("{id:int}/entries/{entryId:int}")]
  public async Task<IActionResult> RemoveEntry(int id, int entryId)
  {
    await tournamentService.RemoveEntryAsync(id, entryId, User.UserId());
    return NoContent();
  }

  // Closes sign-ups, seeds players and builds the bracket
  [HttpPost("{id:int}/start")]
  public async Task<ActionResult<TournamentDetailResponse>> Start(int id)
  {
    var userId = User.UserId();
    var tournament = await tournamentService.StartAsync(id, userId);
    return tournament.ToDetailResponse(userId);
  }
}