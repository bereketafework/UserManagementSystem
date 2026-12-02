// =============================================================================
// FILE    : RoleDtos.cs
// LAYER   : Application -> MultiTenants -> Role
// PURPOSE : Response DTOs for roles and the single mapping point from
//           RoleEntity.
//             RoleSummaryDto - id + name, embedded in users / sign-in / access
//             RoleDto        - full role for the roles screen
// =============================================================================
using Domain.MultiTenants.Role;

namespace Application.MultiTenants.Role;

public sealed record RoleSummaryDto(Guid Id, string Name);

public sealed record RoleDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsSystem,
    bool GrantsAllPermissions,
    IReadOnlyList<string> Permissions,
    int UserCount);

internal static class RoleDtoMapper
{
    public static RoleSummaryDto ToSummary(this RoleEntity entity) => new(entity.Id, entity.Name);

    public static IReadOnlyList<RoleSummaryDto> ToSummaries(this IEnumerable<RoleEntity> roles) =>
        [.. roles.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).Select(r => r.ToSummary())];

    public static RoleDto ToDto(this RoleEntity entity, int userCount) => new(
        entity.Id,
        entity.Name,
        entity.Description,
        entity.IsSystem,
        entity.GrantsAllPermissions,
        entity.Permissions,
        userCount);
}
