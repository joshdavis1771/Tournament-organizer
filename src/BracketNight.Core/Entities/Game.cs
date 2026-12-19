namespace BracketNight.Core.Entities;
public class Game : IEntity
{
  public int Id { get; set; }
  public string Name{ get; set; } = string.Empty;
}