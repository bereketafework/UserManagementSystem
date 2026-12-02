// =============================================================================
// FILE    : TenantSubscriptionRepository.cs
// LAYER   : Infrastructure -> Central -> Subscription
// PURPOSE : EF Core implementation of ITenantSubscriptionRepository (CENTRAL).
//           Never calls SaveChanges - ICentralUnitOfWork commits.
// =============================================================================
using Domain.Central.Subscription;
using Domain.Common.Access;
using Infrastructure.Central.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Central.Subscription;

public sealed class TenantSubscriptionRepository(CentralDbContext context) : ITenantSubscriptionRepository
{
    private DbSet<TenantSubscriptionEntity> Subscriptions => context.Set<TenantSubscriptionEntity>();

    public async Task<IReadOnlyList<TenantSubscriptionEntity>> ListByTenantAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        return await Subscriptions.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<TenantSubscriptionEntity>>> ListByTenantsAsync(
        IReadOnlyCollection<Guid> tenantIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tenantIds);

        List<TenantSubscriptionEntity> rows = tenantIds.Count == 0
            ? []
            : await Subscriptions.AsNoTracking()
                .Where(s => tenantIds.Contains(s.TenantId))
                .ToListAsync(cancellationToken);

        return rows
            .GroupBy(s => s.TenantId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<TenantSubscriptionEntity>)[.. g]);
    }

    public Task<TenantSubscriptionEntity?> GetAsync(Guid tenantId, string productCode, CancellationToken cancellationToken = default)
    {
        string normalized = ProductCatalog.NormalizeCode(productCode);
        return Subscriptions.FirstOrDefaultAsync(
            s => s.TenantId == tenantId && s.ProductCode == normalized,
            cancellationToken);
    }

    public async Task AddAsync(TenantSubscriptionEntity entity, CancellationToken cancellationToken = default)
    {
        await Subscriptions.AddAsync(entity, cancellationToken);
    }

    public Task UpdateAsync(TenantSubscriptionEntity entity, CancellationToken cancellationToken = default)
    {
        Subscriptions.Update(entity);
        return Task.CompletedTask;
    }
}
