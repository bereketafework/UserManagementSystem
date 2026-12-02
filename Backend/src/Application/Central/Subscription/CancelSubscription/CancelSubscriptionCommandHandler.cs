// =============================================================================
// FILE    : CancelSubscriptionCommandHandler.cs
// LAYER   : Application -> Central -> Subscription -> CancelSubscription
// PURPOSE : 404 when the company never subscribed to the product.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.Subscription;
using Domain.Common.Access;
using Domain.Common.Exceptions;
using MediatR;

namespace Application.Central.Subscription.CancelSubscription;

public sealed class CancelSubscriptionCommandHandler(
    ITenantSubscriptionRepository subscriptionRepository,
    ICentralUnitOfWork unitOfWork) : IRequestHandler<CancelSubscriptionCommand>
{
    public async Task Handle(CancelSubscriptionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string productCode = ProductCatalog.NormalizeCode(request.ProductCode);
        TenantSubscriptionEntity subscription =
            await subscriptionRepository.GetAsync(request.TenantId, productCode, cancellationToken)
            ?? throw new NotFoundException($"Tenant '{request.TenantId}' has no '{productCode}' subscription.");

        subscription.Cancel(DateTime.UtcNow);

        await subscriptionRepository.UpdateAsync(subscription, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
