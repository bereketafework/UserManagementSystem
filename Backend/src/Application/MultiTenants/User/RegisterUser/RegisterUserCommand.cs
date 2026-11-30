// =============================================================================
// FILE    : RegisterUserCommand.cs
// LAYER   : Application -> MultiTenants -> User -> RegisterUser
// PURPOSE : Registers a new user inside the resolved company (tenant) DB.
// =============================================================================
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.RegisterUser;

public sealed record RegisterUserCommand(
    string Email,
    string FullName,
    UserRole Role = UserRole.Member) : IRequest<UserDto>;
