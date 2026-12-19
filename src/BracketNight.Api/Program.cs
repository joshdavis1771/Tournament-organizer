using System.Text.Json.Serialization;
using BracketNight.Core.Interfaces;
using BracketNight.Infrastructure.InMemory;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        // Send enums as "Open" instead of 0
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

// Singletons so the in-memory data survives between requests.
// Stage 2 swaps these for EF Core repositories, registered with AddScoped.
builder.Services.AddSingleton<IGameRepository, InMemoryGameRepository>();
builder.Services.AddSingleton<IPlayerRepository, InMemoryPlayerRepository>();
builder.Services.AddSingleton<ITournamentRepository, InMemoryTournamentRepository>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();   // serves /openapi/v1.json
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();