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
    // EF scalar queries expect the column to be called "Value".
    private const string NextIdentifierSql =
        "SELECT nextval('\"" + TenantConfiguration.IdentifierSequence + "\"')::int AS \"Value\"";

    public async Task AddAsync(TenantEntity entity, CancellationToken ct = default)
    {
        await context.Tenants.AddAsync(entity, ct);
    }

    public Task<TenantEntity?> GetByIdAsync(Guid tenantId, CancellationToken ct = default)
    {
        return context.Tenants.FirstOrDefaultAsync(entity => entity.TenantId == tenantId, ct);
    }

    public Task<bool> ExistsByDisplayNameAsync(string displayName, CancellationToken ct = default)
    {
        return context.Tenants.AnyAsync(t => EF.Functions.ILike(t.DisplayName, displayName), ct);
    }

    public Task<int> NextIdentifierAsync(CancellationToken ct = default)
    {
        return context.Database.SqlQueryRaw<int>(NextIdentifierSql).SingleAsync(ct);
    }

    public async Task<(IReadOnlyList<TenantEntity> Items, int Total)> SearchPaginatedAsync(
        string? searchTerm,
        TenantStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        IQueryable<TenantEntity> query = context.Tenants.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(t => EF.Functions.ILike(t.DisplayName, pattern) || EF.Functions.ILike(t.Name, pattern));
        }

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        int total = await query.CountAsync(ct);
        List<TenantEntity> items = await query
            .OrderBy(t => t.DisplayName)
            .ThenBy(t => t.Identifier)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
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
