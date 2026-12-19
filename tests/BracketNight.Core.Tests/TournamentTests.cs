using BracketNight.Core.Enums;
using BracketNight.Core.Exceptions;

namespace BracketNight.Core.Tests;

public class TournamentTests
{
  [Fact]
  public void AddEntry_RejectsTheSamePlayerTwice()
  {
    var tournament = TestData.OpenTournament(1);

    Assert.Throws<ConflictException>(() => tournament.AddEntry(TestData.Player(1), TestData.Start));
  }

  [Fact]
  public void AddEntry_RejectsAFullTournament()
  {
    var tournament = TestData.OpenTournament(2, maxPlayers: 2);

    var ex = Assert.Throws<ConflictException>(() => tournament.AddEntry(TestData.Player(3), TestData.Start));
    Assert.Equal("This tournament is full.", ex.Message);
  }

  [Fact]
  public void AddEntry_RejectsAStartedTournament()
  {
    var tournament = TestData.StartedTournament(2);

    Assert.Throws<ConflictException>(() => tournament.AddEntry(TestData.Player(3), TestData.Start));
  }

  [Fact]
  public void RemoveEntry_RemovesThePlayerWhileOpen()
  {
    var tournament = TestData.OpenTournament(3);

    tournament.RemoveEntry(2);

    Assert.Equal([1, 3], tournament.Entries.Select(e => e.PlayerId));
  }

  [Fact]
  public void RemoveEntry_IsRefusedOnceStarted()
  {
    var tournament = TestData.StartedTournament(3);

    Assert.Throws<ConflictException>(() => tournament.RemoveEntry(2));
  }

  [Fact]
  public void UpdateDetails_CantGoBelowThePlayersAlreadyIn()
  {
    var tournament = TestData.OpenTournament(4);

    Assert.Throws<ConflictException>(() => tournament.UpdateDetails("Test", TestData.Start, 3));
  }

  [Theory]
  [InlineData(1)]
  [InlineData(65)]
  public void UpdateDetails_KeepsThePlayerLimitInRange(int maxPlayers)
  {
    var tournament = TestData.OpenTournament(0);

    Assert.Throws<RuleViolationException>(() => tournament.UpdateDetails("Test", TestData.Start, maxPlayers));
  }

  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  public void Start_NeedsAtLeastTwoPlayers(int players)
  {
    var tournament = TestData.OpenTournament(players);

    Assert.Throws<ConflictException>(() => tournament.Start(new Dictionary<int, int>()));
    Assert.Equal(TournamentStatus.Open, tournament.Status);
  }

  [Fact]
  public void Start_SeedsPlayersAndBuildsTheBracket()
  {
    var tournament = TestData.OpenTournament(5);

    tournament.Start(new Dictionary<int, int> { [5] = 1300 });

    Assert.Equal(TournamentStatus.InProgress, tournament.Status);
    Assert.Equal(1, tournament.EntryForPlayer(5).Seed);
    Assert.Equal(7, tournament.Matches.Count);
    Assert.Equal(3, tournament.RoundCount);
    Assert.All(tournament.Matches, m => Assert.Same(tournament, m.Tournament));
  }

  [Fact]
  public void Start_CanOnlyHappenOnce()
  {
    var tournament = TestData.StartedTournament(4);

    Assert.Throws<ConflictException>(() => tournament.Start(new Dictionary<int, int>()));
  }
}
