// =============================================================================
// FILE    : DatabaseConnectionResolver.cs
// LAYER   : Infrastructure -> Messaging
// PURPOSE : Implements HST IDatabaseConnectionResolver - tells the outbox
//           processor / publisher which databases exist:
//             - central connection string
//             - connection strings of ALL active tenants
//             - connection string of ONE tenant
// WHY     : The HST messaging library is generic; each service plugs in how
//           its own tenants are stored. Reuses TenantConnectionStringHelper.
// =============================================================================
using Domain.Central.External.Tenant;
using HST.Common.Identity.Enums;
using HST.Common.Messaging.Abstractions;
using Infrastructure.Central.Database;
using Infrastructure.MultiTenants.Database.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Messaging;

public sealed class DatabaseConnectionResolver(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    TenantDbOptions tenantDbOptions) : IDatabaseConnectionResolver
{
    public Task<string> GetCentralConnectionAsync(CancellationToken ct)
    {
        string connectionString = configuration.GetConnectionString("CentralDatabase")
            ?? throw new InvalidOperationException("Central database connection string not configured.");
        return Task.FromResult(connectionString);
    }

    public async Task<IEnumerable<(Guid TenantId, string ConnectionString)>> GetTenantConnectionsAsync(CancellationToken ct)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        CentralDbContext centralDb = scope.ServiceProvider.GetRequiredService<CentralDbContext>();

        List<TenantEntity> activeTenants = await centralDb.Tenants
            .AsNoTracking()
            .Where(t => t.Status == TenantStatusType.Active)
            .ToListAsync(ct);

        return activeTenants
            .Select(t => (t.TenantId, TenantConnectionStringHelper.BuildConnectionString(t, tenantDbOptions)))
            .ToList();
    }

    public async Task<string> GetCurrentConnectionAsync(Guid? tenantId, bool isCentral, CancellationToken ct)
    {
        if (isCentral)
        {
            return await GetCentralConnectionAsync(ct);
        }

        if (tenantId is null)
        {
            throw new InvalidOperationException("Cannot resolve connection: no tenant id.");
        }

        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        CentralDbContext centralDb = scope.ServiceProvider.GetRequiredService<CentralDbContext>();

        TenantEntity tenant = await centralDb.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TenantId == tenantId, ct)
            ?? throw new InvalidOperationException($"Tenant {tenantId} not found.");

        return TenantConnectionStringHelper.BuildConnectionString(tenant, tenantDbOptions);
    }
}
