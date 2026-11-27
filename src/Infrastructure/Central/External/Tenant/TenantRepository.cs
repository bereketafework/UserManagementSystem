// =============================================================================
// FILE    : TenantRepository.cs
// LAYER   : Infrastructure -> Central -> External -> Tenant
// PURPOSE : EF Core implementation of ITenantRepository (CENTRAL database).
// WHY     : The only place that knows tenants are stored with EF Core.
//           Does not call SaveChanges - ICentralUnitOfWork commits.
// =============================================================================
using Domain.Central.External.Tenant;
using Infrastructure.Central.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Central.External.Tenant;

public sealed class TenantRepository(CentralDbContext context) : ITenantRepository
{
    public async Task AddAsync(TenantEntity entity, CancellationToken ct = default)
    {
        await context.Tenants.AddAsync(entity, ct);
    }

    public Task<TenantEntity?> GetByIdAsync(Guid tenantId, CancellationToken ct = default)
    {
        return context.Tenants.FirstOrDefaultAsync(entity => entity.TenantId == tenantId, ct);
    }

    public Task UpdateAsync(TenantEntity entity, CancellationToken ct = default)
    {
        context.Tenants.Update(entity);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(TenantEntity entity, CancellationToken ct = default)
    {
        context.Tenants.Remove(entity);
        return Task.CompletedTask;
    }
}
