// =============================================================================
// FILE    : ITenantMigrationRunner.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Applies pending tenant migrations to ALL active tenant databases.
// WHY     : Invoked by `dotnet run -- migrate-all-tenants` (Program.cs), i.e.
//           `make migrate-tenant-dev` / CI after a deployment.
// IMPL    : Infrastructure/MultiTenants/Database/Services/TenantMigrationRunner.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public interface ITenantMigrationRunner
{
    Task MigrateAllAsync(CancellationToken ct);
}
