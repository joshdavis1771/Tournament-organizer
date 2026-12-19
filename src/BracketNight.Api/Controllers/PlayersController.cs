using BracketNight.Api.Auth;
using BracketNight.Api.Dtos;
using BracketNight.Core.Interfaces;
using BracketNight.Core.ReadModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BracketNight.Api.Controllers;

// A player is created with their account (POST /api/auth/register), so there's no
// POST here. Signed-in users see and change their own player through /me.
[ApiController]
[Route("api/players")]
public class PlayersController(IPlayerRepository players, IUnitOfWork unitOfWork) : ControllerBase
{
  [HttpGet]
  [AllowAnonymous]
  public async Task<ActionResult<IEnumerable<PlayerResponse>>> GetAll()
  {
    var all = await players.GetAllAsync();
    return Ok(all.Select(player => player.ToResponse()));
  }

  // A player's profile: ratings per game, totals and recent matches
  [HttpGet("{id:int}")]
  [AllowAnonymous]
  public async Task<ActionResult<PlayerProfile>> GetById(int id)
  {
    var profile = await players.GetProfileAsync(id);
    if (profile is null)
    {
      return NotFound();
    }

    return profile;
  }

  // The signed-in user's own player
  [HttpGet("me")]
  public async Task<ActionResult<PlayerResponse>> GetMe()
  {
    var player = await players.GetByUserIdAsync(User.UserId());
    if (player is null)
    {
      return NotFound();
    }

    return player.ToResponse();
  }

  // Change your own gamer tag
  [HttpPut("me")]
  public async Task<IActionResult> UpdateMe(PlayerRequest request)
  {
    var player = await players.GetByUserIdAsync(User.UserId());
    if (player is null)
    {
      return NotFound();
    }

    var gamerTag = request.GamerTag.Trim();
    if (await players.GamerTagExistsAsync(gamerTag, exceptId: player.Id))
    {
      return Problem(detail: $"The gamer tag {gamerTag} is taken.", statusCode: StatusCodes.Status409Conflict);
    }

    player.GamerTag = gamerTag;
    await unitOfWork.SaveChangesAsync();
    return NoContent();
  }
}