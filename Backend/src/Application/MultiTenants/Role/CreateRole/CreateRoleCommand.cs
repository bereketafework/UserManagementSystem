// =============================================================================
// FILE    : CreateRoleCommand.cs
// LAYER   : Application -> MultiTenants -> Role -> CreateRole
// PURPOSE : Creates a custom role in the current company.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Role.CreateRole;

public sealed record CreateRoleCommand(
    string Name,
    string? Description,
    IReadOnlyList<string> Permissions) : IRequest<RoleDto>;
