// =============================================================================
// FILE    : UserRequests.cs
// LAYER   : WebAPI -> MultiTenants -> Contracts -> User
// PURPOSE : HTTP request contracts for registering and updating tenant users.
// =============================================================================
using Domain.MultiTenants.User;

namespace WebAPI.MultiTenants.Contracts.User;

public sealed class RegisterUserRequest
{
    public required string Email { get; init; }

    public required string FullName { get; init; }

    public UserRole Role { get; init; } = UserRole.Member;
}

public sealed class UpdateUserRequest
{
    public string? FullName { get; init; }

    public UserRole? Role { get; init; }

    public bool? IsActive { get; init; }
}
