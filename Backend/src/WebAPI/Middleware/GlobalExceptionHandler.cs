// =============================================================================
// FILE    : GlobalExceptionHandler.cs
// LAYER   : WebAPI -> Middleware
// PURPOSE : Turns ANY unhandled exception into an RFC 7807 ProblemDetails
//           response (application/problem+json):
//             {
//               "type": "...", "title": "...", "status": 404,
//               "detail": "Order with id '...' was not found.",
//               "instance": "/user-management-service/...",
//               "errorCode": "not_found", "traceId": "...",
//               "errors": { "CustomerName": ["..."] }   // validation only
//             }
// MAPPING : AppException subclasses (Domain/Common/Exceptions) -> 400/401/403/
//           404/409; SecurityException -> 403; anything else -> 500 with a
//           GENERIC message (internal details are logged, never returned).
// WHY     : Uses ASP.NET Core's built-in IExceptionHandler + ProblemDetails
//           standard, so any HTTP client / front-end library understands the
//           error format and controllers never need try/catch.
// WIRED IN: WebAPIDependencyInjection (AddProblemDetails + AddExceptionHandler)
//           and Program.cs (app.UseExceptionHandler()).
// =============================================================================
using System.Diagnostics;
using System.Security;
using Domain.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Middleware;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        (int status, string title, string errorCode) = Map(exception);

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation("Request {Method} {Path} failed with {Status}: {Message}", httpContext.Request.Method, httpContext.Request.Path, status, exception.Message);
        }

        ProblemDetails problem = exception is ValidationException validation
            ? new ValidationProblemDetails(validation.Errors.ToDictionary(e => e.Key, e => e.Value))
            : new ProblemDetails();

        problem.Status = status;
        problem.Title = title;
        problem.Detail = status >= StatusCodes.Status500InternalServerError
            ? "An unexpected error occurred. Use the traceId when reporting this problem."
            : exception.Message;
        problem.Instance = httpContext.Request.Path;
        problem.Extensions["errorCode"] = errorCode;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static (int Status, string Title, string ErrorCode) Map(Exception exception) => exception switch
    {
        ValidationException e => (StatusCodes.Status400BadRequest, "Validation failed", e.ErrorCode),
        BadRequestException e => (StatusCodes.Status400BadRequest, "Bad request", e.ErrorCode),
        UnauthorizedException e => (StatusCodes.Status401Unauthorized, "Unauthorized", e.ErrorCode),
        ForbiddenException e => (StatusCodes.Status403Forbidden, "Forbidden", e.ErrorCode),
        SecurityException => (StatusCodes.Status403Forbidden, "Forbidden", "forbidden"),
        NotFoundException e => (StatusCodes.Status404NotFound, "Resource not found", e.ErrorCode),
        ConflictException e => (StatusCodes.Status409Conflict, "Conflict", e.ErrorCode),
        AppException e => (StatusCodes.Status400BadRequest, "Bad request", e.ErrorCode),
        BadHttpRequestException e => (e.StatusCode, "Bad request", "bad_request"),
        _ => (StatusCodes.Status500InternalServerError, "Internal server error", "internal_error"),
    };
}
