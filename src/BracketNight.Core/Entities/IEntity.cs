namespace BracketNight.Core.Entities;
// Anything with an Id. Lets the in-memory repository work with any entity.
public interface IEntity
{
  int Id{ get; set; }
}