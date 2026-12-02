// =============================================================================
// FILE    : UpdateUserCommand.cs
// LAYER   : Application -> MultiTenants -> User -> UpdateUser
// PURPOSE : Partially updates a company user: display name, active flag and/or
//           the full set of roles (RoleIds replaces the current roles).
//           Only affects the current company.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.User.UpdateUser;

public sealed record UpdateUserCommand(
    Guid Id,
    string? FullName,
    bool? IsActive,
    IReadOnlyList<Guid>? RoleIds) : IRequest<UserDto>;
