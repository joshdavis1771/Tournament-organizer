namespace BracketNight.Api.Dtos;
public record PlayerRequest(string GamerTaq);
public record PlayerResponse(int Id, string GamerTag);