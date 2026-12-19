using BracketNight.Core.Entities;
using BracketNight.Core.Enums;
using BracketNight.Core.Interfaces;
using BracketNight.Core.ReadModels;
using BracketNight.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BracketNight.Infrastructure.Repositories;

public class PlayerRepository(BracketNightDbContext db) : IPlayerRepository
{
  public async Task<IReadOnlyList<Player>> GetAllAsync() =>
    await db.Players.AsNoTracking().OrderBy(player => player.GamerTag).ToListAsync();

  public Task<Player?> GetByIdAsync(int id) =>
    db.Players.FirstOrDefaultAsync(player => player.Id == id);

  public Task<Player?> GetByUserIdAsync(string userId) =>
    db.Players.FirstOrDefaultAsync(player => player.UserId == userId);

  public Task<bool> GamerTagExistsAsync(string gamerTag, int? exceptId = null) =>
    db.Players.AnyAsync(player => player.GamerTag == gamerTag && player.Id != exceptId);

  public void Add(Player player) => db.Players.Add(player);

  public async Task<PlayerProfile?> GetProfileAsync(int id, int recentMatches = 10)
  {
    var player = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    if (player is null)
    {
      return null;
    }

    var ratings = await db.Ratings
      .AsNoTracking()
      .Where(r => r.PlayerId == id)
      .OrderByDescending(r => r.Value)
      .Select(r => new PlayerGameRating(r.GameId, r.Game.Name, r.Value, r.MatchesPlayed, r.Wins, r.MatchesPlayed - r.Wins))
      .ToListAsync();

    var tournamentsPlayed = await db.Entries.CountAsync(e => e.PlayerId == id);

    // Winning a finished tournament's final (the match with no next match)
    var tournamentsWon = await db.Matches.CountAsync(m =>
      m.NextMatchId == null
      && m.WinnerEntry != null
      && m.WinnerEntry.PlayerId == id
      && m.Tournament.Status == TournamentStatus.Finished);

    var played = db.Matches
      .AsNoTracking()
      .Where(m => m.Status == MatchStatus.Finished
        && !m.IsBye
        && (m.PlayerOneEntry!.PlayerId == id || m.PlayerTwoEntry!.PlayerId == id));

    var matchesPlayed = await played.CountAsync();
    var matchesWon = await played.CountAsync(m => m.WinnerEntry!.PlayerId == id);

    var recent = await played
      .OrderByDescending(m => m.FinishedAt)
      .ThenByDescending(m => m.Id)
      .Take(recentMatches)
      .Select(m => new
      {
        m.Id,
        m.TournamentId,
        TournamentName = m.Tournament.Name,
        GameName = m.Tournament.Game!.Name,
        m.Round,
        PlayerOneId = m.PlayerOneEntry!.PlayerId,
        PlayerOneTag = m.PlayerOneEntry.Player.GamerTag,
        PlayerTwoId = m.PlayerTwoEntry!.PlayerId,
        PlayerTwoTag = m.PlayerTwoEntry.Player.GamerTag,
        m.ScoreOne,
        m.ScoreTwo,
        WinnerPlayerId = m.WinnerEntry!.PlayerId,
        m.PlayerOneRatingChange,
        m.PlayerTwoRatingChange,
        m.FinishedAt
      })
      .ToListAsync();

    var recentMatchesForPlayer = recent.Select(m =>
    {
      var isPlayerOne = m.PlayerOneId == id;
      return new RecentMatch(
        m.Id,
        m.TournamentId,
        m.TournamentName,
        m.GameName,
        m.Round,
        isPlayerOne ? m.PlayerTwoId : m.PlayerOneId,
        isPlayerOne ? m.PlayerTwoTag : m.PlayerOneTag,
        (isPlayerOne ? m.ScoreOne : m.ScoreTwo) ?? 0,
        (isPlayerOne ? m.ScoreTwo : m.ScoreOne) ?? 0,
        m.WinnerPlayerId == id,
        isPlayerOne ? m.PlayerOneRatingChange : m.PlayerTwoRatingChange,
        m.FinishedAt ?? default);
    }).ToList();

    return new PlayerProfile(
      player.Id,
      player.GamerTag,
      ratings,
      tournamentsPlayed,
      tournamentsWon,
      matchesWon,
      matchesPlayed - matchesWon,
      recentMatchesForPlayer);
  }
}
