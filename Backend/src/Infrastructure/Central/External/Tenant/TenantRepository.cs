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

    public async Task<IReadOnlyList<TenantEntity>> ListAsync(CancellationToken ct = default)
    {
        return await context.Tenants.AsNoTracking().OrderBy(t => t.DisplayName).ToListAsync(ct);
    }

    public Task<TenantEntity?> GetByDisplayNameAsync(string displayName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(displayName);

        // Equality on upper() instead of ILike: ILike would treat '%' and '_' in user input as wildcards.
        string normalized = displayName.Trim().ToUpperInvariant();

        // The lambda is translated to SQL upper("DisplayName") = @normalized; the culture /
        // StringComparison overloads these analyzers suggest cannot be translated by EF Core.
#pragma warning disable CA1304, CA1311, CA1862
        return context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.DisplayName.ToUpper() == normalized, ct);
#pragma warning restore CA1304, CA1311, CA1862
    }

    public Task<bool> ExistsByDisplayNameAsync(string displayName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(displayName);

        // Exact, case-insensitive match. ILike would treat "%" and "_" in a company name as
        // wildcards and report false duplicates (e.g. "A%" matching every name starting with "A").
        string normalized = displayName.Trim().ToUpperInvariant();

#pragma warning disable CA1304, CA1311, CA1862 // translated to SQL upper(); see GetByDisplayNameAsync
        return context.Tenants.AnyAsync(t => t.DisplayName.ToUpper() == normalized, ct);
#pragma warning restore CA1304, CA1311, CA1862
    }

    public Task<bool> ExistsByDatabaseNameAsync(string databaseName, CancellationToken ct = default)
    {
        return context.Tenants.AnyAsync(t => EF.Functions.ILike(t.Name, databaseName), ct);
    }

    public Task<int> NextIdentifierAsync(CancellationToken ct = default)
    {
        return context.Database.SqlQueryRaw<int>(NextIdentifierSql).SingleAsync(ct);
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
