using System.Text.Json.Serialization;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using BracketNight.Api.Errors;
using BracketNight.Api.Validation;
using BracketNight.Core.Services;
using BracketNight.Infrastructure;
using BracketNight.Infrastructure.Data;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Sign-in with bearer tokens (see AuthController). Every endpoint needs a signed-in
// user unless it's marked [AllowAnonymous].
builder.Services
    .AddAuthentication(IdentityConstants.BearerScheme)
    .AddBearerToken(IdentityConstants.BearerScheme);

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    
builder.Services
    .AddControllers(options => options.Filters.Add<ValidationFilter>())
    .AddJsonOptions(options =>
        // Send enums as "Open" instead of 0
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

// Errors come back as ProblemDetails JSON. Rule violations from Core
// (DomainException) are mapped to 400/403/404/409 by DomainExceptionHandler.
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Instance ??= $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}");
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// Request validators in Api/Validation, run by ValidationFilter before each action
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// EF Core, the DbContext and the repositories
builder.Services.AddInfrastructure(builder.Configuration);

// Core services
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<TournamentService>();
builder.Services.AddScoped<MatchService>();

// GET /health checks the API is up and can reach the database. App Service and the
// pipeline's smoke test both call it.
builder.Services.AddHealthChecks().AddDbContextCheck<BracketNightDbContext>();

// In Azure the React app is served from a different origin (Static Web Apps), so the
// browser needs the API's permission to call it. Terraform sets Cors__AllowedOrigins__0.
// Locally the Vite proxy keeps everything on one origin, so the list is empty.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

// Requests, errors, dependencies and logs go to Application Insights. Azure sets the
// connection string as an app setting; without one (locally, in tests) this is skipped.
if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor();
}

var app = builder.Build();

await app.Services.InitialiseDatabaseAsync(app.Environment);

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();   // was app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors();   // before auth, so the browser's preflight OPTIONS request isn't refused with 401
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();
