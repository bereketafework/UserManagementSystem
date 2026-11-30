// =============================================================================
// FILE    : TenantDbContextDesignTimeFactory.cs
// LAYER   : Infrastructure -> MultiTenants -> Database
// PURPOSE : Lets `dotnet ef migrations add ... --context TenantDbContext` create
//           a TenantDbContext at DESIGN time.
// WHY     : At runtime the tenant connection string comes from the current
//           request, which does not exist when the EF CLI runs. EF Core looks
//           for an IDesignTimeDbContextFactory first and uses it instead.
//           `migrations add` only needs the MODEL - it never connects - so any
//           syntactically valid connection string works. Applying tenant
//           migrations is done by `make migrate-tenant-*` (TenantMigrationRunner).
// OVERRIDE: set env var TENANT_DESIGN_TIME_CONNECTION to use a real database.
// =============================================================================
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.MultiTenants.Database;

public sealed class TenantDbContextDesignTimeFactory : IDesignTimeDbContextFactory<TenantDbContext>
{
    private const string FallbackConnectionString =
        "Host=localhost;Port=5432;Database=user_management_service_tenant_design;Username=postgres;Password=postgres";

    public TenantDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("TENANT_DESIGN_TIME_CONNECTION")
            ?? FallbackConnectionString;

        DbContextOptions<TenantDbContext> options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(TenantDbContext).Assembly.FullName))
            .Options;

        return new TenantDbContext(options);
    }
}
