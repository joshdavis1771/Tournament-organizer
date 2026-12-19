using BracketNight.Core.Brackets;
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
  public List<Match> Matches { get; set; } = [];

  public bool IsFull => Entries.Count >= MaxPlayers;

  public int RoundCount => Matches.Count == 0 ? 0 : Matches.Max(match => match.Round);

  // The only match in the last round
  public Match? Final => Matches.SingleOrDefault(match => match.Round == RoundCount);

  // Closes sign-ups, seeds players by their rating for this game and builds the bracket
  public void Start(IReadOnlyDictionary<int, int> ratingsByPlayerId)
  {
    EnsureOpen("This tournament has already started.");

    if (Entries.Count < MinPlayers)
    {
      throw new ConflictException($"A tournament needs at least {MinPlayers} players to start.");
    }

    var seeded = Seeding.AssignSeeds(Entries, ratingsByPlayerId);
    Matches = BracketBuilder.Build(seeded);
    foreach (var match in Matches)
    {
      match.Tournament = this;
    }

    Status = TournamentStatus.InProgress;
  }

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

  public bool IsOrganisedBy(string userId) => OrganiserId == userId;

  public void EnsureOrganiser(string userId, string action)
  {
    if (!IsOrganisedBy(userId))
    {
      throw new ForbiddenException($"Only the organiser can {action}.");
    }
  }

  public Entry? EntryForUser(string userId) =>
    Entries.SingleOrDefault(entry => entry.Player.UserId == userId);

  private void EnsureOpen(string message)
  {
    if (Status != TournamentStatus.Open)
    {
      throw new ConflictException(message);
    }
  }
}
