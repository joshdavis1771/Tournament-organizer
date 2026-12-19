using BracketNight.Core.Entities;
using BracketNight.Core.Exceptions;
using BracketNight.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BracketNight.Infrastructure.Identity;

public class AccountService(UserManager<AppUser> userManager, BracketNightDbContext db)
{
  // Creates the account and its player profile together: if either fails, neither is saved
  public async Task<AppUser> RegisterAsync(string email, string password, string gamerTag)
  {
    if (await db.Players.AnyAsync(p => p.GamerTag == gamerTag))
    {
      throw new ConflictException($"The gamer tag {gamerTag} is taken.");
    }

    if (await userManager.FindByEmailAsync(email) is not null)
    {
      throw new ConflictException("An account with that email already exists. Sign in instead.");
    }

    // EnableRetryOnFailure means our own transaction has to run inside the execution strategy
    var strategy = db.Database.CreateExecutionStrategy();
    return await strategy.ExecuteAsync(async () =>
    {
      await using var transaction = await db.Database.BeginTransactionAsync();

      var user = new AppUser { UserName = email, Email = email };
      var result = await userManager.CreateAsync(user, password);
      if (!result.Succeeded)
      {
        throw new RuleViolationException(string.Join(" ", result.Errors.Select(e => e.Description)));
      }

      db.Players.Add(new Player { UserId = user.Id, GamerTag = gamerTag });
      await db.SaveChangesAsync();
      await transaction.CommitAsync();
      return user;
    });
  }
}
