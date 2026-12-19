using System.Text.Json.Serialization;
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

var app = builder.Build();

await app.Services.InitialiseDatabaseAsync(app.Environment);

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();   // was app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
