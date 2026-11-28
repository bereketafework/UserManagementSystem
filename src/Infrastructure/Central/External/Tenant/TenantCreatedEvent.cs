// =============================================================================
// FILE    : TenantCreatedEvent.cs
// LAYER   : Infrastructure -> Central -> External -> Tenant
// PURPOSE : CONTRACT of the `identity.tenant.created` event published by the
//           identity service (wrapped in IntegrationEvent<TenantCreatedEvent>).
// WHY     : The identity service owns tenants; this service only keeps a local
//           copy. Keep this record in sync with the publisher: add fields,
//           never rename/remove them (old messages must still deserialize).
//           Db*Hash fields carry the ENCRYPTED connection details of a tenant
//           with a dedicated database server (SharedDatabaseServer = false).
// =============================================================================
using Domain.Central.External.Tenant;

namespace Infrastructure.Central.External.Tenant;

public sealed record TenantCreatedEvent(
    Guid TenantId,
    int Identifier,
    string Name,
    TenantStatus Status,
    DateTime CreatedAt,
    bool SharedDatabaseServer,
    string? DbHostHash,
    string? DbPortHash,
    string? DbUsernameHash,
    string? DbPasswordHash,
    string? TimeZone = null,
    string? DefaultLocale = null);
