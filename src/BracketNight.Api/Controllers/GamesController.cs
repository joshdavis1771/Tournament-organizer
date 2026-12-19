using BracketNight.Api.Dtos;
using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;
using BracketNight.Core.ReadModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace BracketNight.Api.Controllers;

[ApiController]
[Route("api/games")]
public class GamesController(IGameRepository games, IRatingRepository ratings, IUnitOfWork unitOfWork) : ControllerBase
{
  [HttpGet]
  [AllowAnonymous]
  public async Task<ActionResult<IEnumerable<GameResponse>>> GetAll()
  {
    var all = await games.GetAllAsync();
    return Ok(all.Select(game => game.ToResponse()));
  }

  [HttpGet("{id:int}")]
  [AllowAnonymous]
  public async Task<ActionResult<GameResponse>> GetById(int id)
  {
    var game = await games.GetByIdAsync(id);
    if (game is null)
    {
      return NotFound();
    }

    return game.ToResponse();
  }

  // The top-rated players for a game. Only players who have played a match are listed.
  [HttpGet("{id:int}/leaderboard")]
  [AllowAnonymous]
  public async Task<ActionResult<IEnumerable<LeaderboardRow>>> Leaderboard(int id, [FromQuery] int top = 20)
  {
    if (!await games.ExistsAsync(id))
    {
      return NotFound();
    }

    return Ok(await ratings.GetLeaderboardAsync(id, Math.Clamp(top, 1, 100)));
  }

  [HttpPost]
  public async Task<ActionResult<GameResponse>> Create(GameRequest request)
  {
    var name = request.Name.Trim();
    if (await games.NameExistsAsync(name))
    {
      return Problem(detail: $"{name} is already on the list.", statusCode: StatusCodes.Status409Conflict);
    }

    var game = new Game { Name = name };
    games.Add(game);
    await unitOfWork.SaveChangesAsync();

    // 201 Created, with a Location header pointing at GET /api/games/{id}
    return CreatedAtAction(nameof(GetById), new { id = game.Id }, game.ToResponse());
  }

  [HttpPut("{id:int}")]
  [AllowAnonymous]
  public async Task<IActionResult> Update(int id, GameRequest request)
  {
    var game = await games.GetByIdAsync(id);
    if (game is null)
    {
      return NotFound();
    }

    var name = request.Name.Trim();
    if (await games.NameExistsAsync(name, exceptId: id))
    {
      return Problem(detail: $"{name} is already on the list.", statusCode: StatusCodes.Status409Conflict);
    }

    // The game is tracked, so changing it and saving is enough
    game.Name = name;
    await unitOfWork.SaveChangesAsync();
    return NoContent();
  }

  [HttpDelete("{id:int}")]
  public async Task<IActionResult> Delete(int id)
  {
    var game = await games.GetByIdAsync(id);
    if (game is null)
    {
      return NotFound();
    }

    if (await games.HasTournamentsAsync(id))
    {
      return Problem(detail: "Tournaments use this game, so it can't be deleted.", statusCode: StatusCodes.Status409Conflict);
    }

    games.Remove(game);
    await unitOfWork.SaveChangesAsync();
    return NoContent();
  }
}
