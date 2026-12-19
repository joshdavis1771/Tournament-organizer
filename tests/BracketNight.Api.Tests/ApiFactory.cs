using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BracketNight.Api.Tests;

// Runs the real API in memory against its own SQLite file, so tests don't need
// SQL Server. The "Testing" environment skips the demo data.
public class ApiFactory : WebApplicationFactory<Program>
{
  private readonly string _databasePath =
    Path.Combine(Path.GetTempPath(), $"bracketnight-test-{Guid.NewGuid():N}.db");

  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");
    builder.UseSetting("Database:Provider", "Sqlite");
    builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath};Pooling=False");
  }

  protected override void Dispose(bool disposing)
  {
    base.Dispose(disposing);
    File.Delete(_databasePath);
  }
}