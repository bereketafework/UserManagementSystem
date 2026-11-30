// =============================================================================
// FILE    : ValidationBehavior.cs
// LAYER   : WebAPI -> Middleware
// PURPOSE : MediatR pipeline behavior that runs ALL FluentValidation validators
//           of a request BEFORE its handler. If any rule fails it throws
//           Domain.Common.Exceptions.ValidationException, which
//           GlobalExceptionHandler returns as a 400 ValidationProblemDetails
//           ({ "errors": { "Property": ["message", ...] } }).
// WHY     : No handler ever has to call `validator.Validate(...)` manually and
//           no invalid request reaches business logic.
// REGISTERED IN: WebAPIDependencyInjection.AddWebAPI()
// =============================================================================
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace WebAPI.Middleware;

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        IValidator<TRequest>[] validatorList = validators.ToArray();
        if (validatorList.Length == 0)
        {
            return await next(cancellationToken);
        }

        var context = new ValidationContext<TRequest>(request);

        ValidationResult[] results = await Task.WhenAll(
            validatorList.Select(v => v.ValidateAsync(context, cancellationToken)));

        var errors = results
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .GroupBy(f => f.PropertyName, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);

        if (errors.Count != 0)
        {
            throw new Domain.Common.Exceptions.ValidationException(errors);
        }

        return await next(cancellationToken);
    }
}
