using BracketNight.Api.Dtos;
using BracketNight.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace BracketNight.Api.Controllers;

// Sign-up and sign-in. A successful call returns a bearer token response:
//   { "tokenType": "Bearer", "accessToken": "...", "expiresIn": 3600, "refreshToken": "..." }
// Send the access token as "Authorization: Bearer <accessToken>" on every other request,
// and swap the refresh token for a new pair at /api/auth/refresh before it expires.
[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController(
  AccountService accounts,
  UserManager<AppUser> userManager,
  SignInManager<AppUser> signInManager,
  IOptionsMonitor<BearerTokenOptions> bearerOptions,
  TimeProvider clock) : ControllerBase
{
  // Creates an account and its player profile, then signs the new user in
  [HttpPost("register")]
  public async Task<IActionResult> Register(RegisterRequest request)
  {
    var user = await accounts.RegisterAsync(request.Email.Trim(), request.Password, request.GamerTag.Trim());
    return await SignInAsync(user);
  }

  [HttpPost("login")]
  public async Task<IActionResult> Login(LoginRequest request)
  {
    var user = await userManager.FindByEmailAsync(request.Email.Trim());
    if (user is null)
    {
      return WrongDetails();
    }

    var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
    if (result.IsLockedOut)
    {
      return Problem(detail: "Too many wrong passwords. Try again in a few minutes.", statusCode: StatusCodes.Status429TooManyRequests);
    }

    return result.Succeeded ? await SignInAsync(user) : WrongDetails();
  }

  // Swaps a refresh token for a new access token and refresh token
  [HttpPost("refresh")]
  public async Task<IActionResult> Refresh(RefreshRequest request)
  {
    var protector = bearerOptions.Get(IdentityConstants.BearerScheme).RefreshTokenProtector;
    var ticket = protector.Unprotect(request.RefreshToken);

    if (ticket?.Properties.ExpiresUtc is not { } expiresUtc
        || clock.GetUtcNow() >= expiresUtc
        || await signInManager.ValidateSecurityStampAsync(ticket.Principal) is not { } user)
    {
      return Problem(detail: "Your session has expired. Sign in again.", statusCode: StatusCodes.Status401Unauthorized);
    }

    return await SignInAsync(user);
  }

  // The bearer token handler writes the token JSON as the response
  private async Task<IActionResult> SignInAsync(AppUser user)
  {
    var principal = await signInManager.CreateUserPrincipalAsync(user);
    return SignIn(principal, IdentityConstants.BearerScheme);
  }

  private ObjectResult WrongDetails() =>
    Problem(detail: "That email and password don't match an account.", statusCode: StatusCodes.Status401Unauthorized);
}
