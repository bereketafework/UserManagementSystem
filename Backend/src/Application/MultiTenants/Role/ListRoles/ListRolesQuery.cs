// =============================================================================
// FILE    : ListRolesQuery.cs
// LAYER   : Application -> MultiTenants -> Role -> ListRoles
// PURPOSE : All roles of the current company with their user counts.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Role.ListRoles;

public sealed record ListRolesQuery : IRequest<IReadOnlyList<RoleDto>>;
