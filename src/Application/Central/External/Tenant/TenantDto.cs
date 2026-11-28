// =============================================================================
// FILE    : TenantDto.cs
// LAYER   : Application -> Central -> External -> Tenant
// PURPOSE : Response shape of the tenant administration endpoints.
// WHY     : Never return TenantEntity itself - it holds database connection
//           details (host, user, password hashes) that must not leave the
//           service.
// =============================================================================
using Domain.Central.External.Tenant;

namespace Application.Central.External.Tenant;

public sealed record TenantDto(
    Guid TenantId,
    int Identifier,
    string DisplayName,
    string DatabaseName,
    TenantStatus Status,
    string TimeZone,
    string DefaultLocale,
    bool SharedDatabaseServer,
    DateTime LastSyncedAt);

internal static class TenantDtoMapper
{
    public static TenantDto ToDto(this TenantEntity entity) => new(
        entity.TenantId,
        entity.Identifier,
        entity.DisplayName,
        entity.Name,
        entity.Status,
        entity.TimeZone,
        entity.DefaultLocale,
        entity.SharedDatabaseServer,
        entity.LastSyncedAt);
}
