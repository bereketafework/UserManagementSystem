// =============================================================================
// FILE    : ListRolesQueryHandler.cs
// LAYER   : Application -> MultiTenants -> Role -> ListRoles
// PURPOSE : System roles first, then custom roles by name.
// =============================================================================
using Domain.MultiTenants.Role;
using MediatR;

namespace Application.MultiTenants.Role.ListRoles;

public sealed class ListRolesQueryHandler(IRoleRepository roleRepository)
    : IRequestHandler<ListRolesQuery, IReadOnlyList<RoleDto>>
{
    public async Task<IReadOnlyList<RoleDto>> Handle(ListRolesQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        IReadOnlyList<RoleEntity> roles = await roleRepository.ListAsync(cancellationToken);
        IReadOnlyDictionary<Guid, int> userCounts = await roleRepository.CountUsersPerRoleAsync(cancellationToken);

        return
        [
            .. roles
                .OrderByDescending(r => r.IsSystem)
                .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                .Select(r => r.ToDto(userCounts.GetValueOrDefault(r.Id))),
        ];
    }
}
