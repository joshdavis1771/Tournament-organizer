namespace BracketNight.Core.Interfaces;

// Saves every change made through the repositories in one transaction.
// The EF Core DbContext implements this.
public interface IUnitOfWork
{
  Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
