using BracketNight.Api.Dtos;
using BracketNight.Core.Entities;
using BracketNight.Core.Enums;
using BracketNight.Core.Interfaces;
using BracketNight.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace BracketNight.Api.Controllers;

[ApiController]
[Route("api/tournaments")]
public class TournamentsController(ITournamentRepository tournaments, IGameRepository games) : ControllerBase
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
  public async Task<ActionResult<TournamentResponse>> GetById(int id)
  {
    var tournament = await tournaments.GetByIdAsync(id);
    if (tournament is null)
    {
      return NotFound();
    }

    return tournament.ToResponse();
  }

  [HttpPost]
  public async Task<ActionResult<TournamentResponse>> Create(CreateTournamentRequest request)
  {
    // Temporary checks: these move into FluentValidation in Stage 5
    if (request.MaxPlayers < 2)
    {
      return Problem(detail: "A tournament needs at least 2 players.", statusCode: StatusCodes.Status400BadRequest);
    }

    if (await games.GetByIdAsync(request.GameId) is null)
    {
      return Problem(detail: $"Game {request.GameId} doesn't exist.", statusCode: StatusCodes.Status400BadRequest);
    }

    var tournament = await tournaments.AddAsync(new Tournament
    {
      Name = request.Name,
      GameId = request.GameId,
      StartsAt = request.StartsAt,
      MaxPlayers = request.MaxPlayers,
      Format = TournamentFormat.SingleElimination,
      Status = TournamentStatus.Open,
      JoinCode = JoinCodeGenerator.Generate(),
      OrganiserId = DevUserId
    });

    return CreatedAtAction(nameof(GetById), new { id = tournament.Id }, tournament.ToResponse());
  }

  [HttpPut("{id:int}")]
  public async Task<IActionResult> Update(int id, UpdateTournamentRequest request)
  {
    var tournament = await tournaments.GetByIdAsync(id);
    if (tournament is null)
    {
      return NotFound();
    }

    if (tournament.Status != TournamentStatus.Open)
    {
      return Problem(detail: "Only open tournaments can be changed.", statusCode: StatusCodes.Status409Conflict);
    }

    if (request.MaxPlayers < 2)
    {
      return Problem(detail: "A tournament needs at least 2 players.", statusCode: StatusCodes.Status400BadRequest);
    }

    tournament.Name = request.Name;
    tournament.StartsAt = request.StartsAt;
    tournament.MaxPlayers = request.MaxPlayers;

    await tournaments.UpdateAsync(tournament);
    return NoContent();
  }

  [HttpDelete("{id:int}")]
  public async Task<IActionResult> Delete(int id)
  {
    return await tournaments.DeleteAsync(id) ? NoContent() : NotFound();
  }
}
