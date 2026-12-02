// =============================================================================
// FILE    : ListTenantSubscriptionsQueryHandler.cs
// LAYER   : Application -> Central -> Subscription -> ListTenantSubscriptions
// PURPOSE : 404 for an unknown company, otherwise its subscriptions.
// =============================================================================
using Domain.Central.External.Tenant;
using Domain.Central.Subscription;
using Domain.Common.Exceptions;
using MediatR;

namespace Application.Central.Subscription.ListTenantSubscriptions;

public sealed class ListTenantSubscriptionsQueryHandler(
    ITenantRepository tenantRepository,
    ITenantSubscriptionRepository subscriptionRepository)
    : IRequestHandler<ListTenantSubscriptionsQuery, IReadOnlyList<SubscriptionDto>>
{
    public async Task<IReadOnlyList<SubscriptionDto>> Handle(ListTenantSubscriptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        _ = await tenantRepository.GetByIdAsync(request.TenantId, cancellationToken)
            ?? throw new NotFoundException($"Tenant '{request.TenantId}' was not found.");

        IReadOnlyList<TenantSubscriptionEntity> subscriptions =
            await subscriptionRepository.ListByTenantAsync(request.TenantId, cancellationToken);

        DateTime utcNow = DateTime.UtcNow;
        return [.. subscriptions.OrderBy(s => s.ProductCode, StringComparer.Ordinal).Select(s => s.ToDto(utcNow))];
    }
}
