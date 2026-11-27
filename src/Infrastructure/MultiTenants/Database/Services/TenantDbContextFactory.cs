// =============================================================================
// FILE    : TenantDbContextFactory.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : Creates a TenantDbContext for the current tenant:
//           connection string (ITenantConnectionStringProvider) + Npgsql +
//           the audit interceptor.
// WHY     : AddDbContext cannot be used because the connection string differs
//           per request. Called lazily by TenantUnitOfWork.DbContext.
// =============================================================================
using Application.Abstractions.Interfaces;
using Infrastructure.Common.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.MultiTenants.Database.Services;

public sealed class TenantDbContextFactory(
    ITenantConnectionStringProvider connectionStringProvider,
    AuditableEntitySaveChangesInterceptor auditInterceptor)
{
    public TenantDbContext Create()
    {
        string connectionString = connectionStringProvider.GetConnectionString();
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Tenant connection string is not set.");
        }

        DbContextOptions<TenantDbContext> options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(TenantDbContext).Assembly.FullName))
            .AddInterceptors(auditInterceptor)
            .Options;

        return new TenantDbContext(options);
    }
}
