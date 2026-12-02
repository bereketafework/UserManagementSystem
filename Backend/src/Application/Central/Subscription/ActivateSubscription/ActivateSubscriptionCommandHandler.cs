// =============================================================================
// FILE    : ActivateSubscriptionCommandHandler.cs
// LAYER   : Application -> Central -> Subscription -> ActivateSubscription
// PURPOSE : Creates the (company, product) row on first purchase, otherwise
//           reactivates / renews the existing row.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.Central.Subscription;
using Domain.Common.Access;
using Domain.Common.Exceptions;
using MediatR;

namespace Application.Central.Subscription.ActivateSubscription;

public sealed class ActivateSubscriptionCommandHandler(
    ITenantRepository tenantRepository,
    ITenantSubscriptionRepository subscriptionRepository,
    ICentralUnitOfWork unitOfWork) : IRequestHandler<ActivateSubscriptionCommand, SubscriptionDto>
{
    public async Task<SubscriptionDto> Handle(ActivateSubscriptionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        _ = await tenantRepository.GetByIdAsync(request.TenantId, cancellationToken)
            ?? throw new NotFoundException($"Tenant '{request.TenantId}' was not found.");

        string productCode = ProductCatalog.NormalizeCode(request.ProductCode);
        DateTime utcNow = DateTime.UtcNow;

        TenantSubscriptionEntity? subscription =
            await subscriptionRepository.GetAsync(request.TenantId, productCode, cancellationToken);

        if (subscription is null)
        {
            subscription = TenantSubscriptionEntity.Create(request.TenantId, productCode, utcNow, request.ExpiresAt);
            await subscriptionRepository.AddAsync(subscription, cancellationToken);
        }
        else
        {
            subscription.Activate(utcNow, request.ExpiresAt);
            await subscriptionRepository.UpdateAsync(subscription, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return subscription.ToDto(utcNow);
    }
}
