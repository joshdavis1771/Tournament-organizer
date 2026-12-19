using BracketNight.Api.Dtos;
using BracketNight.Core.Entities;
using BracketNight.Core.Services;
using FluentValidation;

namespace BracketNight.Api.Validation;

// Input rules, kept out of the controllers. Rules that depend on what's in the database
// (a full tournament, a gamer tag that's taken) live in Core and the controllers.
public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
  public RegisterRequestValidator()
  {
    RuleFor(r => r.Email).NotEmpty().WithMessage("Enter your email address.")
      .EmailAddress().WithMessage("Enter a valid email address.");
    RuleFor(r => r.Password).NotEmpty().WithMessage("Enter a password.")
      .MinimumLength(8).WithMessage("A password is at least 8 characters.");
    RuleFor(r => r.GamerTag).ValidGamerTag();
  }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
  public LoginRequestValidator()
  {
    RuleFor(r => r.Email).NotEmpty().WithMessage("Enter your email address.");
    RuleFor(r => r.Password).NotEmpty().WithMessage("Enter your password.");
  }
}
public class GameRequestValidator : AbstractValidator<GameRequest>
{
  public GameRequestValidator()
  {
    RuleFor(r => r.Name).NotEmpty().WithMessage("Enter the game's name.")
      .MaximumLength(100);
  }
}

public class PlayerRequestValidator : AbstractValidator<PlayerRequest>
{
  public PlayerRequestValidator()
  {
    RuleFor(r => r.GamerTag).ValidGamerTag();
  }
}

public class CreateTournamentRequestValidator : AbstractValidator<CreateTournamentRequest>
{
  public CreateTournamentRequestValidator()
  {
    RuleFor(r => r.Name).ValidTournamentName();
    RuleFor(r => r.GameId).GreaterThan(0).WithMessage("Choose a game.");
    RuleFor(r => r.StartsAt).NotEmpty().WithMessage("Choose a start date and time.");
    RuleFor(r => r.MaxPlayers).ValidPlayerLimit();
  }
}

public class UpdateTournamentRequestValidator : AbstractValidator<UpdateTournamentRequest>
{
  public UpdateTournamentRequestValidator()
  {
    RuleFor(r => r.Name).ValidTournamentName();
    RuleFor(r => r.StartsAt).NotEmpty().WithMessage("Choose a start date and time.");
    RuleFor(r => r.MaxPlayers).ValidPlayerLimit();
  }
}

public class JoinTournamentRequestValidator : AbstractValidator<JoinTournamentRequest>
{
  public JoinTournamentRequestValidator()
  {
    RuleFor(r => r.JoinCode)
      .NotEmpty().WithMessage("Enter a join code.")
      .Must(code => code.Trim().Length == JoinCodeGenerator.Length)
      .WithMessage($"A join code is {JoinCodeGenerator.Length} characters.");
  }
}

public class MatchResultRequestValidator : AbstractValidator<MatchResultRequest>
{
  public MatchResultRequestValidator()
  {
    RuleFor(r => r.ScoreOne).GreaterThanOrEqualTo(0).WithMessage("Scores can't be negative.");
    RuleFor(r => r.ScoreTwo).GreaterThanOrEqualTo(0).WithMessage("Scores can't be negative.");
    RuleFor(r => r).Must(r => r.ScoreOne != r.ScoreTwo)
      .WithName("Score")
      .WithMessage("A match can't end in a draw. Play a decider.");
  }
}

public static class SharedRules
{
  public static IRuleBuilderOptions<T, string> ValidGamerTag<T>(this IRuleBuilder<T, string> rule) =>
    rule
      .NotEmpty().WithMessage("Enter a gamer tag.")
      .Length(2, 30).WithMessage("A gamer tag is 2 to 30 characters.")
      .Matches("^[A-Za-z0-9_.-]+$").WithMessage("A gamer tag can use letters, numbers, dots, dashes and underscores.");

  public static IRuleBuilderOptions<T, string> ValidTournamentName<T>(this IRuleBuilder<T, string> rule) =>
    rule
      .NotEmpty().WithMessage("Enter a name for the tournament.")
      .MaximumLength(100).WithMessage("A tournament name is at most 100 characters.");

  public static IRuleBuilderOptions<T, int> ValidPlayerLimit<T>(this IRuleBuilder<T, int> rule) =>
    rule
      .GreaterThanOrEqualTo(Tournament.MinPlayers).WithMessage($"A tournament needs at least {Tournament.MinPlayers} players.")
      .LessThanOrEqualTo(Tournament.MaxPlayersLimit).WithMessage($"A tournament can have at most {Tournament.MaxPlayersLimit} players.");
}
