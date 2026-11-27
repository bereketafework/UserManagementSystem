// =============================================================================
// FILE    : TenantConnectionStringProvider.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : Returns the connection string of the CURRENT tenant's database.
// HOW     : current TenantId (ITenantContext) -> TenantEntity (cached in
//           HttpContext.Items by HttpTenantContextResolver, otherwise read from
//           the central DB) -> TenantConnectionStringHelper.
// WHY     : Used by TenantDbContextFactory every time a TenantDbContext is
//           created, so each request talks to the right tenant database.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Infrastructure.Central.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.MultiTenants.Database.Services;

public sealed class TenantConnectionStringProvider(
    CentralDbContext centralDb,
    ITenantContext tenantContext,
    TenantDbOptions options,
    IHttpContextAccessor httpContextAccessor) : ITenantConnectionStringProvider
{
    public string GetConnectionString()
    {
        Guid tenantId = tenantContext.TenantId;

        TenantEntity tenant = httpContextAccessor.HttpContext?.Items[typeof(TenantEntity)] as TenantEntity
            ?? centralDb.Tenants.AsNoTracking().SingleOrDefault(t => t.TenantId == tenantId)
            ?? throw new InvalidOperationException($"Tenant {tenantId} not found.");

        if (tenant.TenantId != tenantId)
        {
            throw new InvalidOperationException("The cached tenant does not match the active tenant context.");
        }

        return TenantConnectionStringHelper.BuildConnectionString(tenant, options);
    }
}
