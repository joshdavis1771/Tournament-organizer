using System.Security.Claims;

namespace BracketNight.Api.Auth;

public static class ClaimsPrincipalExtensions
{
  // The signed-in user's account id (AspNetUsers.Id), or null when nobody is signed in
  public static string? UserIdOrNull(this ClaimsPrincipal user) =>
    user.FindFirstValue(ClaimTypes.NameIdentifier);

  // Only call this where [Authorize] (or the fallback policy) guarantees a signed-in user
  public static string UserId(this ClaimsPrincipal user) =>
    user.UserIdOrNull() ?? throw new InvalidOperationException("No user is signed in.");
}
