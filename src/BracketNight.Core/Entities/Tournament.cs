using BracketNight.Core.Enums;
using BracketNight.Core.Exceptions;

namespace BracketNight.Core.Entities;

public class Tournament
{
  public const int MinPlayers = 2;
  public const int MaxPlayersLimit = 64;

  public int Id { get; set; }
  public int GameId { get; set; }
  public Game? Game { get; set; }
  public string OrganiserId { get; set; } = string.Empty;
  public string Name { get; set; } = string.Empty;
  public DateTime StartsAt { get; set; }
  public TournamentFormat Format { get; set; } = TournamentFormat.SingleElimination;
  public int MaxPlayers { get; set; }
  public string JoinCode { get; set; } = string.Empty;
  public TournamentStatus Status { get; set; } = TournamentStatus.Open;
  public List<Entry> Entries { get; set; } = [];

  public bool IsFull => Entries.Count >= MaxPlayers;

  public void UpdateDetails(string name, DateTime startsAt, int maxPlayers)
  {
    EnsureOpen("Only open tournaments can be changed.");

    if (maxPlayers < MinPlayers || maxPlayers > MaxPlayersLimit)
    {
      throw new RuleViolationException($"A tournament needs between {MinPlayers} and {MaxPlayersLimit} players.");
    }

    if (maxPlayers < Entries.Count)
    {
      throw new ConflictException($"{Entries.Count} players have already joined, so the limit can't go below that.");
    }

    Name = name;
    StartsAt = startsAt;
    MaxPlayers = maxPlayers;
  }

  public Entry AddEntry(Player player, DateTime joinedAt)
  {
    EnsureOpen("Sign-ups for this tournament are closed.");

    if (Entries.Any(entry => entry.PlayerId == player.Id))
    {
      throw new ConflictException($"{player.GamerTag} has already joined this tournament.");
    }

    if (IsFull)
    {
      throw new ConflictException("This tournament is full.");
    }

    var newEntry = new Entry { Tournament = this, Player = player, PlayerId = player.Id, JoinedAt = joinedAt };
    Entries.Add(newEntry);
    return newEntry;
  }

  public void RemoveEntry(int entryId)
  {
    EnsureOpen("Players can only be removed before the tournament starts.");

    var entry = Entries.SingleOrDefault(e => e.Id == entryId)
      ?? throw new NotFoundException($"Entry {entryId} isn't in this tournament.");

    Entries.Remove(entry);
  }

  private void EnsureOpen(string message)
  {
    if (Status != TournamentStatus.Open)
    {
      throw new ConflictException(message);
    }
  }
}
