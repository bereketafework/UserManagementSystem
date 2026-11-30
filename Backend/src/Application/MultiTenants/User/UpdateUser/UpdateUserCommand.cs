// =============================================================================
// FILE    : UpdateUserCommand.cs
// LAYER   : Application -> MultiTenants -> User -> UpdateUser
// PURPOSE : PATCH-style update of a company user (fullName, role, isActive).
// =============================================================================
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.UpdateUser;

public sealed record UpdateUserCommand(
    Guid Id,
    string? FullName,
    UserRole? Role,
    bool? IsActive) : IRequest<UserDto>;
