// =============================================================================
// FILE    : UserRoleRules.cs
// LAYER   : Application -> MultiTenants -> User
// PURPOSE : Shared rules for assigning roles to a company's users:
//             - every requested role must exist in this company
//             - a company must always keep one active Administrator, so it can
//               never lock itself out of user and role management
// =============================================================================
using Domain.Common.Exceptions;
using Domain.MultiTenants.Role;
using Domain.MultiTenants.User;

namespace Application.MultiTenants.User;

internal static class UserRoleRules
{
    public const string LastAdministratorMessage =
        "A company must keep at least one active Administrator. Make someone else an Administrator first.";

    public static async Task<IReadOnlyList<RoleEntity>> LoadRolesAsync(
        IRoleRepository roleRepository,
        IReadOnlyCollection<Guid>? requestedRoleIds,
        CancellationToken cancellationToken)
    {
        Guid[] roleIds = requestedRoleIds is { Count: > 0 }
            ? [.. requestedRoleIds.Distinct()]
            : [SystemRoles.MemberId];

        IReadOnlyList<RoleEntity> roles = await roleRepository.GetByIdsAsync(roleIds, cancellationToken);
        if (roles.Count != roleIds.Length)
        {
            Guid[] missing = [.. roleIds.Where(id => roles.All(r => r.Id != id))];
            throw new BadRequestException($"Role(s) not found: {string.Join(", ", missing)}.");
        }

        return roles;
    }

    // Call BEFORE changing `user`: refuses when it is the last active Administrator
    // and the change would remove that (demote, deactivate or remove the user).
    public static async Task EnsureCompanyKeepsAnAdministratorAsync(
        IUserRepository userRepository,
        UserEntity user,
        bool remainsActiveAdministrator,
        CancellationToken cancellationToken)
    {
        bool isActiveAdministrator = user.IsActive && user.HasRole(SystemRoles.AdministratorId);
        if (!isActiveAdministrator || remainsActiveAdministrator)
        {
            return;
        }

        int otherAdministrators = await userRepository.CountActiveWithRoleAsync(
            SystemRoles.AdministratorId, excludeUserId: user.Id, cancellationToken);

        if (otherAdministrators == 0)
        {
            throw new BadRequestException(LastAdministratorMessage);
        }
    }
}
