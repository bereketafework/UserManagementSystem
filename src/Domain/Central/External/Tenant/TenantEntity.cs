// =============================================================================
// FILE    : TenantEntity.cs
// LAYER   : Domain -> Central -> External -> Tenant
// PURPOSE : A LOCAL COPY of a tenant that is owned by the Identity Service.
//           Stored in this service's CENTRAL database.
// WHY     : "External" = this service does NOT own tenants. Identity Service
//           publishes `identity.tenant.created`; our CreateTenantConsumer
//           (Infrastructure) saves a copy here. Every request then uses this
//           row to (1) check the tenant is Active and (2) build the tenant's
//           database connection string - without calling Identity Service.
// FIELDS  : Name           = tenant DATABASE name (prefix + identifier).
//           SharedDatabaseServer = true  -> DB lives on our shared Postgres
//                                  false -> tenant has a dedicated server
//                                           (DbHost/DbPort/DbUsername/...).
// NOTE    : Not a BaseEntity - its Id comes from Identity Service (TenantId).
// =============================================================================
using HST.Common.Identity.Enums;

namespace Domain.Central.External.Tenant;

public sealed class TenantEntity
{
    public Guid TenantId { get; set; }
    public int Identifier { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TimeZone { get; set; } = string.Empty;
    public string DefaultLocale { get; set; } = string.Empty;
    public TenantStatusType Status { get; set; }
    public bool SharedDatabaseServer { get; set; }
    public bool SharedFileServer { get; set; }
    public string AiMode { get; set; } = string.Empty;
    public string? DbHost { get; set; }
    public int? DbPort { get; set; }
    public string? DbUsername { get; set; }
    public string? DbPassword { get; set; }
    public string? DbHostHash { get; set; }
    public string? DbPortHash { get; set; }
    public string? DbUsernameHash { get; set; }
    public string? DbPasswordHash { get; set; }
    public DateTime LastSyncedAt { get; set; }
}
