using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace BracketNight.Api.Tests;

// Stage 8: what Azure needs from the API. App Service and the pipeline call /health,
// and the React app on Static Web Apps calls the API from another origin.
public class HealthAndCorsTests(HealthAndCorsTests.CorsApiFactory factory) : IClassFixture<HealthAndCorsTests.CorsApiFactory>
{
  private const string WebOrigin = "https://web.example.com";

  // The same API, with the front end's origin allowed the way Terraform sets it
  public class CorsApiFactory : ApiFactory
  {
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
      base.ConfigureWebHost(builder);
      builder.UseSetting("Cors:AllowedOrigins:0", WebOrigin);
    }
  }

  [Fact]
  public async Task HealthIsPublicAndChecksTheDatabase()
  {
    var response = await factory.CreateClient().GetAsync("/health");

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
  }

  [Fact]
  public async Task TheFrontEndsPreflightIsAllowed()
  {
    // Before a POST with a bearer token, the browser asks permission with OPTIONS
    var request = new HttpRequestMessage(HttpMethod.Options, "/api/tournaments");
    request.Headers.Add("Origin", WebOrigin);
    request.Headers.Add("Access-Control-Request-Method", "POST");
    request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

    var response = await factory.CreateClient().SendAsync(request);

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal(WebOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
  }

  [Fact]
  public async Task ErrorsCanBeReadByTheFrontEnd()
  {
    // Without the CORS header the browser hides the ProblemDetails message from the app
    var request = new HttpRequestMessage(HttpMethod.Get, "/api/tournaments/999999");
    request.Headers.Add("Origin", WebOrigin);

    var response = await factory.CreateClient().SendAsync(request);

    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    Assert.Equal(WebOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
  }

  [Fact]
  public async Task OtherSitesAreNotAllowed()
  {
    var request = new HttpRequestMessage(HttpMethod.Get, "/api/games");
    request.Headers.Add("Origin", "https://somewhere-else.example.com");

    var response = await factory.CreateClient().SendAsync(request);

    Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
  }
}
