using Microsoft.AspNetCore.Identity;

namespace BracketNight.Infrastructure.Identity;

// A sign-in account, stored by ASP.NET Core Identity in the AspNetUsers table.
// Each account has exactly one Player (Player.UserId), created when they register.
public class AppUser : IdentityUser;
