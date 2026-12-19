using BracketNight.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BracketNight.Api.Errors;

// Turns a DomainException thrown anywhere in a request into a ProblemDetails response.
// Anything else falls through to the default handler, which returns a plain 500.
public class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
  public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
  {
    if (exception is not DomainException domainException)
    {
      return false;
    }

    var status = domainException switch
    {
      RuleViolationException => StatusCodes.Status400BadRequest,
      ForbiddenException => StatusCodes.Status403Forbidden,
      NotFoundException => StatusCodes.Status404NotFound,
      ConflictException => StatusCodes.Status409Conflict,
      _ => StatusCodes.Status400BadRequest
    };

    httpContext.Response.StatusCode = status;
    return await problemDetails.TryWriteAsync(new ProblemDetailsContext
    {
      HttpContext = httpContext,
      Exception = exception,
      ProblemDetails = new ProblemDetails
      {
        Status = status,
        Detail = domainException.Message
      }
    });
  }
}
