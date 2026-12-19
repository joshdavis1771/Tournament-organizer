using System.Net;
using System.Net.Http.Json;
using BracketNight.Api.Dtos;

namespace BracketNight.Api.Tests;

// Stage 6: only the organiser can change a result, and only the two players
// (or the organiser) can report one.
public class ResultPermissionTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
  [Fact]
  public async Task APlayerCannotChangeSomeoneElsesResult()
  {
    var (organiser, alex, sam, outsider, match) = await StartTwoPlayerTournamentAsync();

    // The organiser records Alex winning 2-0
    var report = await organiser.PostAsJsonAsync($"/api/matches/{match.Id}/result", new { scoreOne = 2, scoreTwo = 0 });
    Assert.Equal(HttpStatusCode.OK, report.StatusCode);

    // Sam, who lost, tries to flip it. So does someone who isn't in the tournament.
    var samTries = await sam.PutAsJsonAsync($"/api/matches/{match.Id}/result", new { scoreOne = 0, scoreTwo = 2 });
    var outsiderTries = await outsider.PutAsJsonAsync($"/api/matches/{match.Id}/result", new { scoreOne = 0, scoreTwo = 2 });

    Assert.Equal(HttpStatusCode.Forbidden, samTries.StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, outsiderTries.StatusCode);

    // The result hasn't changed
    var tournament = await (await alex.GetAsync($"/api/tournaments/{match.TournamentId}")).ReadAsync<TournamentDetailResponse>();
    var final = tournament.Rounds.Single().Matches.Single();
    Assert.Equal((2, 0), (final.ScoreOne, final.ScoreTwo));
  }

  [Fact]
  public async Task SomeoneNotInTheMatchCannotReportIt()
  {
    var (_, _, _, outsider, match) = await StartTwoPlayerTournamentAsync();

    var response = await outsider.PostAsJsonAsync($"/api/matches/{match.Id}/result", new { scoreOne = 2, scoreTwo = 0 });

    Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
  }

  [Fact]
  public async Task PlayersReportingTheSameScore_RecordsTheResult()
  {
    var (_, alex, sam, _, match) = await StartTwoPlayerTournamentAsync();

    var first = await alex.PostAsJsonAsync($"/api/matches/{match.Id}/result", new { scoreOne = 2, scoreTwo = 1 });
    var second = await sam.PostAsJsonAsync($"/api/matches/{match.Id}/result", new { scoreOne = 2, scoreTwo = 1 });

    Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
    Assert.Equal(HttpStatusCode.OK, second.StatusCode);
    var tournament = await second.ReadAsync<TournamentDetailResponse>();
    Assert.Equal("Finished", tournament.Status.ToString());
  }

  [Fact]
  public async Task ChangingAResultWithoutSigningIn_Returns401()
  {
    var (_, _, _, _, match) = await StartTwoPlayerTournamentAsync();
    var anonymous = factory.CreateClient();

    var response = await anonymous.PutAsJsonAsync($"/api/matches/{match.Id}/result", new { scoreOne = 0, scoreTwo = 2 });

    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
  }

  private record CreatedMatch(int TournamentId, int Id);

  // An organiser, two players in a started tournament (one match: the final) and an outsider
  private async Task<(HttpClient Organiser, HttpClient Alex, HttpClient Sam, HttpClient Outsider, CreatedMatch Match)>
    StartTwoPlayerTournamentAsync()
  {
    var id = Guid.NewGuid().ToString("N")[..6];   // unique names, since tests share a database
    var organiser = await factory.SignedInClientAsync($"org_{id}");
    var alex = await factory.SignedInClientAsync($"alex_{id}");
    var sam = await factory.SignedInClientAsync($"sam_{id}");
    var outsider = await factory.SignedInClientAsync($"out_{id}");

    var game = await (await organiser.PostAsJsonAsync("/api/games", new { name = $"Game {id}" })).ReadAsync<GameResponse>();
    var created = await organiser.PostAsJsonAsync("/api/tournaments",
      new { name = "Test night", gameId = game.Id, startsAt = DateTime.UtcNow.AddDays(1), maxPlayers = 2 });
    var tournament = await created.ReadAsync<TournamentDetailResponse>();

    // Alex joins first, so Alex is seed 1 and player one in the final
    (await alex.PostAsJsonAsync("/api/tournaments/join", new { joinCode = tournament.JoinCode })).EnsureSuccessStatusCode();
    (await sam.PostAsJsonAsync("/api/tournaments/join", new { joinCode = tournament.JoinCode })).EnsureSuccessStatusCode();

    var started = await (await organiser.PostAsync($"/api/tournaments/{tournament.Id}/start", null)).ReadAsync<TournamentDetailResponse>();
    var final = started.Rounds.Single().Matches.Single();
    return (organiser, alex, sam, outsider, new CreatedMatch(tournament.Id, final.Id));
  }
}