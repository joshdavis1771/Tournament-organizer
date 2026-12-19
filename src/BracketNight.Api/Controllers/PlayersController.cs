using BracketNight.Api.Dtos;
using BracketNight.Core.Entities;
using BracketNight.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BracketNight.Api.Controllers;

[ApiController]
[Route("api/players")]
public class PlayersController(IPlayerRepository players) : ControllerBase
{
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
    var player = await players.AddAsync(new Player
    {
      UserId = DevUserId,
            GamerTag = request.GamerTag
        });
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

        player.GamerTag = request.GamerTag;
        await players.UpdateAsync(player);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        return await players.DeleteAsync(id) ? NoContent() : NotFound();
    }
}
