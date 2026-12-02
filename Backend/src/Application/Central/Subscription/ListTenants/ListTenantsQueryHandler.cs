// =============================================================================
// FILE    : ListTenantsQueryHandler.cs
// LAYER   : Application -> Central -> Subscription -> ListTenants
// PURPOSE : Two central queries: tenants, then all their subscriptions.
// =============================================================================
using Domain.Central.External.Tenant;
using Domain.Central.Subscription;
using MediatR;

namespace Application.Central.Subscription.ListTenants;

public sealed class ListTenantsQueryHandler(
    ITenantRepository tenantRepository,
    ITenantSubscriptionRepository subscriptionRepository) : IRequestHandler<ListTenantsQuery, IReadOnlyList<TenantSummaryDto>>
{
    public async Task<IReadOnlyList<TenantSummaryDto>> Handle(ListTenantsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        IReadOnlyList<TenantEntity> tenants = await tenantRepository.ListAsync(cancellationToken);
        IReadOnlyDictionary<Guid, IReadOnlyList<TenantSubscriptionEntity>> subscriptions =
            await subscriptionRepository.ListByTenantsAsync([.. tenants.Select(t => t.TenantId)], cancellationToken);

        DateTime utcNow = DateTime.UtcNow;
        return
        [
            .. tenants.Select(tenant => new TenantSummaryDto(
                tenant.TenantId,
                tenant.DisplayName,
                tenant.Status,
                [
                    .. subscriptions.GetValueOrDefault(tenant.TenantId, [])
                        .Where(s => s.IsActiveAt(utcNow))
                        .Select(s => s.ProductCode)
                        .Order(StringComparer.Ordinal),
                ])),
        ];
    }
}
