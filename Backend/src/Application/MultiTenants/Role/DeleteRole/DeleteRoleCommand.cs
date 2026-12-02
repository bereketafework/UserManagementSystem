// =============================================================================
// FILE    : DeleteRoleCommand.cs
// LAYER   : Application -> MultiTenants -> Role -> DeleteRole
// PURPOSE : Deletes a custom role that no user holds any more.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Role.DeleteRole;

public sealed record DeleteRoleCommand(Guid Id) : IRequest;
