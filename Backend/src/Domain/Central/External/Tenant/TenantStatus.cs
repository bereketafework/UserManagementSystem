// =============================================================================
// FILE    : TenantStatus.cs
// LAYER   : Domain -> Central -> External -> Tenant
// PURPOSE : Lifecycle state of a tenant, as published by the identity service.
// WHY     : Only Active tenants can call tenant endpoints, receive outbox
//           events or be migrated (see HttpTenantContextResolver,
//           DatabaseConnectionResolver, TenantMigrationRunner).
//           Values are explicit because they are stored as integers - never
//           renumber them, only append.
// =============================================================================
namespace Domain.Central.External.Tenant;

public enum TenantStatus
{
    Pending = 0,
    Active = 1,
    Suspended = 2,
    Deactivated = 3,
}
