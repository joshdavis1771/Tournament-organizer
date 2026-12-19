namespace BracketNight.Api.Dtos;
public record GameRequest(string Name);
public record GameResponse(int Id, string Name);