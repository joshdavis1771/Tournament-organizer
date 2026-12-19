using BracketNight.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BracketNight.Api.Errors;

// Turns a DomainException thrown anywhere in a request into a ProblemDetails response.
// Anything else falls through to the default handler, which returns a 500 ProblemDetails
// without the exception details.
public class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
  public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
  {
    var (status, detail) = exception switch
    {
      RuleViolationException e => (StatusCodes.Status400BadRequest, e.Message),
      ForbiddenException e => (StatusCodes.Status403Forbidden, e.Message),
      NotFoundException e => (StatusCodes.Status404NotFound, e.Message),
      ConflictException e => (StatusCodes.Status409Conflict, e.Message),

      // Two requests raced and a unique index stopped the second one,
      // e.g. two people taking the same gamer tag at the same moment
      DbUpdateException => (StatusCodes.Status409Conflict, "That change clashed with another one. Refresh and try again."),
      _ => (0, "")
    };

    if (status == 0)
    {
      return false;
    }

    httpContext.Response.StatusCode = status;
    return await problemDetails.TryWriteAsync(new ProblemDetailsContext
    {
      HttpContext = httpContext,
      Exception = exception,
      ProblemDetails = new ProblemDetails
      {
        Status = status,
        Detail = detail
      }
    });
  }
}
