// =============================================================================
// FILE    : RegisterUserCommand.cs
// LAYER   : Application -> MultiTenants -> User -> RegisterUser
// PURPOSE : Adds a person to the current company with the given roles
//           (default: Member). Works for brand-new emails and for people who
//           already have an account in another company.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.User.RegisterUser;

public sealed record RegisterUserCommand(
    string Email,
    string FullName,
    IReadOnlyList<Guid>? RoleIds = null) : IRequest<UserDto>;
