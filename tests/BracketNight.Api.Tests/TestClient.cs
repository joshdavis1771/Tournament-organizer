using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BracketNight.Api.Tests;

// Small helpers so each test reads as a list of steps
public static class TestClient
{
  public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
  {
    Converters = { new JsonStringEnumConverter() }
  };

  private record TokenResponse(string AccessToken);

  // Registers a new account and returns a client signed in as it
  public static async Task<HttpClient> SignedInClientAsync(this ApiFactory factory, string gamerTag)
  {
    var client = factory.CreateClient();
    var response = await client.PostAsJsonAsync("/api/auth/register",
      new { email = $"{gamerTag}@example.com", password = "Password123", gamerTag });
    response.EnsureSuccessStatusCode();

    var token = await response.Content.ReadFromJsonAsync<TokenResponse>(Json);
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
    return client;
  }

  public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
    (await response.Content.ReadFromJsonAsync<T>(Json))!;
}