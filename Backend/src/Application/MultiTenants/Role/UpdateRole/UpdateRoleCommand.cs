// =============================================================================
// FILE    : UpdateRoleCommand.cs
// LAYER   : Application -> MultiTenants -> Role -> UpdateRole
// PURPOSE : Replaces the name, description and permissions of a custom role.
//           Takes effect for its users on their next request.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Role.UpdateRole;

public sealed record UpdateRoleCommand(
    Guid Id,
    string Name,
    string? Description,
    IReadOnlyList<string> Permissions) : IRequest<RoleDto>;
