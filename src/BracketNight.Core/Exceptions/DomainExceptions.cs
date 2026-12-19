namespace BracketNight.Core.Exceptions;

// Thrown by Core when a rule is broken. The API turns each kind into a ProblemDetails
// response with the matching status code (see Api/Errors/DomainExceptionHandler.cs).
public abstract class DomainException(string message) : Exception(message);

// 400: the request breaks a rule, e.g. a drawn score
public class RuleViolationException(string message) : DomainException(message);

// 403: signed in, but not allowed to do this, e.g. a player changing a result
public class ForbiddenException(string message) : DomainException(message);

// 404: the thing being asked for doesn't exist
public class NotFoundException(string message) : DomainException(message);

// 409: the request clashes with the current state, e.g. joining a full tournament
public class ConflictException(string message) : DomainException(message);
