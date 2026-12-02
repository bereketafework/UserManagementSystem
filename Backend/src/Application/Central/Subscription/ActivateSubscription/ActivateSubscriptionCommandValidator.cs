// =============================================================================
// FILE    : ActivateSubscriptionCommandValidator.cs
// LAYER   : Application -> Central -> Subscription -> ActivateSubscription
// PURPOSE : Known, subscribable product and a future expiry date.
// =============================================================================
using Domain.Common.Access;
using FluentValidation;

namespace Application.Central.Subscription.ActivateSubscription;

public sealed class ActivateSubscriptionCommandValidator : AbstractValidator<ActivateSubscriptionCommand>
{
    public ActivateSubscriptionCommandValidator()
    {
        RuleFor(x => x.TenantId).NotEmpty();

        RuleFor(x => x.ProductCode)
            .Must(ProductCatalog.IsSubscribable)
            .WithMessage(x =>
                $"'{x.ProductCode}' is not a product a company can subscribe to. " +
                $"Use one of: {string.Join(", ", ProductCatalog.Subscribable.Select(p => p.Code))}.");

        RuleFor(x => x.ExpiresAt)
            .Must(expiresAt => expiresAt is null || expiresAt.Value.ToUniversalTime() > DateTime.UtcNow)
            .WithMessage("The expiry date must be in the future.");
    }
}
