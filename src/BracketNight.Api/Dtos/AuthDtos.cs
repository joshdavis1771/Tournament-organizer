namespace BracketNight.Api.Dtos;

public record RegisterRequest(string Email, string Password, string GamerTag);

public record LoginRequest(string Email, string Password);

public record RefreshRequest(string RefreshToken);
