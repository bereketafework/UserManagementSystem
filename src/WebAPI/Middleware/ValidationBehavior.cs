// =============================================================================
// FILE    : ValidationBehavior.cs
// LAYER   : WebAPI -> Middleware
// PURPOSE : MediatR pipeline behavior that runs ALL FluentValidation validators
//           of a request BEFORE its handler. If any rule fails it throws the
//           HST ValidationException, which the shared exception middleware
//           returns as a structured validation error response.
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

        List<ValidationFailure> failures = results
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .GroupBy(f => new { f.PropertyName, f.ErrorMessage })
            .Select(g => new ValidationFailure(g.Key.PropertyName, g.Key.ErrorMessage))
            .ToList();

        if (failures.Count != 0)
        {
            throw new Shared.ExceptionHandler.Exceptions.ValidationException(failures);
        }

        return await next(cancellationToken);
    }
}
