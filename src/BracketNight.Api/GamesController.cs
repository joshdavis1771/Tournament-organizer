using BracketNight.Api.Dtos;
using BracketNight.Core.;
using BracketNight.Core.Entites;
using BracketNight.Core.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualBasic;

namespace BracketNight.Api.Controllers;
[ApiController]
[Route("api/games")]
public class GamesController(IGameRepository games) : ControllerBase
{
  [HttpGet]
    public async Task<ActionResult<IEnumerable<GameResponse>>> GetAll()
  {
    var all = await games.GetAllAsync();
    return Ok(all.Select(game => game.ToResponce()));
  }
   [HttpGet("{id:int}")]
    public async Task<ActionResult<GameResponse>> GetById(int id)
    {
        var game = await games.GetByIdAsync(id);
        if (game is null)
        {
            return NotFound();
        }

        return game.ToResponse();
    }

    [HttpPost]
    public async Task<ActionResult<GameResponse>> Create(GameRequest request)
    {
        var game = await games.AddAsync(new Game { Name = request.Name });

        // 201 Created, with a Location header pointing at GET /api/games/{id}
        return CreatedAtAction(nameof(GetById), new { id = game.Id }, game.ToResponse());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, GameRequest request)
    {
        var game = await games.GetByIdAsync(id);
        if (game is null)
        {
            return NotFound();
        }

        game.Name = request.Name;
        await games.UpdateAsync(game);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        return await games.DeleteAsync(id) ? NoContent() : NotFound();
    }
}
} 