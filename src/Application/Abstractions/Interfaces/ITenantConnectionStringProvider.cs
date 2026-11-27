// =============================================================================
// FILE    : ITenantConnectionStringProvider.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Returns the PostgreSQL connection string of the CURRENT tenant's
//           database.
// WHY     : Database-per-tenant: every tenant has its own DB, so the
//           connection string is decided at runtime, per request.
// IMPL    : Infrastructure/MultiTenants/Database/Services/TenantConnectionStringProvider.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public interface ITenantConnectionStringProvider
{
    string GetConnectionString();
}
