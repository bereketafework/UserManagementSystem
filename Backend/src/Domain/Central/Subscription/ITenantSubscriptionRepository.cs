// =============================================================================
// FILE    : ITenantSubscriptionRepository.cs
// LAYER   : Domain -> Central -> Subscription
// PURPOSE : Repository contract for company product subscriptions (CENTRAL DB).
// =============================================================================
namespace Domain.Central.Subscription;

public interface ITenantSubscriptionRepository
{
    Task<IReadOnlyList<TenantSubscriptionEntity>> ListByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<TenantSubscriptionEntity>>> ListByTenantsAsync(
        IReadOnlyCollection<Guid> tenantIds,
        CancellationToken cancellationToken = default);

    Task<TenantSubscriptionEntity?> GetAsync(Guid tenantId, string productCode, CancellationToken cancellationToken = default);

    Task AddAsync(TenantSubscriptionEntity entity, CancellationToken cancellationToken = default);

    Task UpdateAsync(TenantSubscriptionEntity entity, CancellationToken cancellationToken = default);
}
