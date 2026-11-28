// =============================================================================
// FILE    : ITenantDatabaseProvisioner.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Creates (provisions), migrates and drops (deprovisions) a tenant
//           database.
// WHY     : When Identity Service creates a tenant, this service must create a
//           database for it and apply the tenant EF Core migrations.
// IMPL    : Infrastructure/MultiTenants/Database/Services/TenantDatabaseProvisioner.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public interface ITenantDatabaseProvisioner
{
    // Database name for a tenant identifier (configured prefix + identifier).
    string BuildDatabaseName(int identifier);

    // Idempotent: creates the database if missing, then applies pending migrations.
    Task ProvisionAsync(Guid tenantId, CancellationToken ct);

    Task MigrateAsync(Guid tenantId, CancellationToken ct);

    Task DeprovisionAsync(Guid tenantId, CancellationToken ct);
}
