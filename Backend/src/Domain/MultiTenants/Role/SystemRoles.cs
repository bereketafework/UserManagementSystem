// =============================================================================
// FILE    : SystemRoles.cs
// LAYER   : Domain -> MultiTenants -> Role
// PURPOSE : Roles that exist in EVERY company database (seeded by the tenant
//           migration with these fixed ids). Never change the ids.
//             Administrator - all permissions of all subscribed products
//             Member        - may view the company's people
// =============================================================================
using Domain.Common.Access;

namespace Domain.MultiTenants.Role;

public static class SystemRoles
{
    public const string AdministratorName = "Administrator";
    public const string MemberName = "Member";

    public static readonly Guid AdministratorId = new("0192f5d0-0000-7000-8000-000000000001");
    public static readonly Guid MemberId = new("0192f5d0-0000-7000-8000-000000000002");

    public static IReadOnlyList<string> MemberPermissions { get; } = [Permissions.Platform.UsersRead];
}
