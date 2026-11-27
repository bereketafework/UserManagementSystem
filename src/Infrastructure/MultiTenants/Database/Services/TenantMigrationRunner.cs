// =============================================================================
// FILE    : TenantMigrationRunner.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : Applies tenant migrations to EVERY active tenant database.
// WHY     : `dotnet ef database update` only knows one connection string; with
//           database-per-tenant we must loop over all tenants. Runs via
//           `dotnet run -- migrate-all-tenants` (see Program.cs / Makefile).
//           One failing tenant does not stop the others; all failures are
//           reported together and the process exits with a non-zero code.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using HST.Common.Identity.Enums;
using Infrastructure.Central.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.MultiTenants.Database.Services;

public sealed class TenantMigrationRunner(
    CentralDbContext centralDb,
    ITenantDatabaseProvisioner provisioner,
    ILogger<TenantMigrationRunner> logger) : ITenantMigrationRunner
{
    public async Task MigrateAllAsync(CancellationToken ct)
    {
        List<TenantEntity> tenants = await centralDb.Tenants
            .AsNoTracking()
            .Where(t => t.Status == TenantStatusType.Active)
            .ToListAsync(ct);

        List<Exception> failures = [];
        foreach (TenantEntity tenant in tenants)
        {
            logger.LogInformation("Migrating tenant {TenantName} (shared server: {Shared})", tenant.Name, tenant.SharedDatabaseServer);

            try
            {
                await provisioner.MigrateAsync(tenant.TenantId, ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to migrate tenant {TenantName}", tenant.Name);
                failures.Add(new InvalidOperationException($"Failed to migrate tenant '{tenant.Name}'.", ex));
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException("One or more tenant migrations failed.", failures);
        }
    }
}
