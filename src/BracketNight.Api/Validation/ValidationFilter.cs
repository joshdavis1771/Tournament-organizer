using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BracketNight.Api.Validation;

// Runs the FluentValidation validator for every action argument that has one, before the
// action runs. Failures come back as a 400 ValidationProblemDetails, the same shape
// ASP.NET Core uses for model binding errors, with the messages also joined into "detail".
public class ValidationFilter(IServiceProvider services) : IAsyncActionFilter
{
  public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
  {
    foreach (var argument in context.ActionArguments.Values)
    {
      if (argument is null)
      {
        continue;
      }

      var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
      if (services.GetService(validatorType) is not IValidator validator)
      {
        continue;
      }

      var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
      if (result.IsValid)
      {
        continue;
      }

      foreach (var error in result.Errors)
      {
        context.ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
      }

      var problem = new ValidationProblemDetails(context.ModelState)
      {
        Status = StatusCodes.Status400BadRequest,
        Detail = string.Join(" ", result.Errors.Select(e => e.ErrorMessage).Distinct())
      };
      context.Result = new BadRequestObjectResult(problem);
      return;
    }

    await next();
  }
}
