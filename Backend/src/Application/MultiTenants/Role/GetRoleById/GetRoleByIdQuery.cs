// =============================================================================
// FILE    : GetRoleByIdQuery.cs
// LAYER   : Application -> MultiTenants -> Role -> GetRoleById
// PURPOSE : One role of the current company.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Role.GetRoleById;

public sealed record GetRoleByIdQuery(Guid Id) : IRequest<RoleDto>;
