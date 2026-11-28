// =============================================================================
// FILE    : AppExceptions.cs
// LAYER   : Domain -> Common -> Exceptions
// PURPOSE : The service's typed exceptions. Throw them from entities and
//           handlers; WebAPI/Middleware/GlobalExceptionHandler turns each one
//           into an RFC 7807 ProblemDetails response:
//             BadRequestException   -> 400   bad_request
//             ValidationException   -> 400   validation_error (+ errors map)
//             UnauthorizedException -> 401   unauthorized
//             ForbiddenException    -> 403   forbidden
//             NotFoundException     -> 404   not_found
//             ConflictException     -> 409   conflict
// WHY     : Controllers stay free of try/catch, and the Domain does not know
//           about HTTP - it only says WHAT went wrong; the WebAPI decides how
//           to present it.
// =============================================================================
namespace Domain.Common.Exceptions;

public abstract class AppException : Exception
{
    protected AppException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    protected AppException(string errorCode, string message, Exception? innerException)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }

    // Stable, machine-readable code returned to clients (snake_case).
    public string ErrorCode { get; }
}

public sealed class BadRequestException(string message) : AppException("bad_request", message);

public sealed class UnauthorizedException(string message) : AppException("unauthorized", message);

public sealed class ForbiddenException(string message) : AppException("forbidden", message);

public sealed class NotFoundException(string message) : AppException("not_found", message);

public sealed class ConflictException(string message) : AppException("conflict", message);

public sealed class ValidationException : AppException
{
    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("validation_error", "One or more validation errors occurred.")
    {
        Errors = errors ?? throw new ArgumentNullException(nameof(errors));
    }

    // Property name -> error messages (same shape as ASP.NET ValidationProblemDetails).
    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
