using BracketNight.Api.Dtos;
using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BracketNight.Api.Controllers;

[ApiController]
[Route("api/players")]
public class PlayersController(IPlayerRepository players, IUnitOfWork unitOfWork) : ControllerBase
{
  // TODO Stage 6: players are created when someone registers, linked to their account
  private const string DevUserId = "dev-user";

  [HttpGet]
  public async Task<ActionResult<IEnumerable<PlayerResponse>>> GetAll()
  {
    var all = await players.GetAllAsync();
    return Ok(all.Select(player => player.ToResponse()));
  }

  [HttpGet("{id:int}")]
  public async Task<ActionResult<PlayerResponse>> GetById(int id)
  {
    var player = await players.GetByIdAsync(id);
    if (player is null)
    {
      return NotFound();
    }

    return player.ToResponse();
  }

  [HttpPost]
  public async Task<ActionResult<PlayerResponse>> Create(PlayerRequest request)
  {
    var gamerTag = request.GamerTag.Trim();
    if (await players.GamerTagExistsAsync(gamerTag))
    {
      return Problem(detail: $"The gamer tag {gamerTag} is taken.", statusCode: StatusCodes.Status409Conflict);
    }

    var player = new Player { UserId = DevUserId, GamerTag = gamerTag };
    players.Add(player);
    await unitOfWork.SaveChangesAsync();

    return CreatedAtAction(nameof(GetById), new { id = player.Id }, player.ToResponse());
  }

  [HttpPut("{id:int}")]
  public async Task<IActionResult> Update(int id, PlayerRequest request)
  {
    var player = await players.GetByIdAsync(id);
    if (player is null)
    {
      return NotFound();
    }

    var gamerTag = request.GamerTag.Trim();
    if (await players.GamerTagExistsAsync(gamerTag, exceptId: id))
    {
      return Problem(detail: $"The gamer tag {gamerTag} is taken.", statusCode: StatusCodes.Status409Conflict);
    }

    player.GamerTag = gamerTag;
    await unitOfWork.SaveChangesAsync();
    return NoContent();
  }
}
