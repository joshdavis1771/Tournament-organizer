using BracketNight.Core.Entities;

namespace BracketNight.Core.Brackets;

public static class Seeding
{
  public const int DefaultRating = 1000;

  // Sorts entries by rating (highest first) and numbers them from 1.
  // Players with the same rating are seeded in the order they joined.
  public static List<Entry> AssignSeeds(IEnumerable<Entry> entries, IReadOnlyDictionary<int, int> ratingsByPlayerId)
  {
    var seeded = entries
      .OrderByDescending(entry => ratingsByPlayerId.GetValueOrDefault(entry.PlayerId, DefaultRating))
      .ThenBy(entry => entry.JoinedAt)
      .ThenBy(entry => entry.Id)
      .ToList();

    for (var i = 0; i < seeded.Count; i++)
    {
      seeded[i].Seed = i + 1;
    }

    return seeded;
  }
}
