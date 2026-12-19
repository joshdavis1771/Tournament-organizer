namespace BracketNight.Api.Dtos;
public record PlayerRequest(string GamerTag);
public record PlayerResponse(int Id, string GamerTag);