// =============================================================================
// FILE    : UserRequests.cs
// LAYER   : WebAPI -> MultiTenants -> Contracts -> User
// PURPOSE : HTTP request bodies for inviting and updating company users.
//           RoleIds replaces the user's roles; leave it out to keep them
//           (update) or to get the Member role (invite).
// =============================================================================
namespace WebAPI.MultiTenants.Contracts.User;

public sealed class RegisterUserRequest
{
    public required string Email { get; init; }

    public required string FullName { get; init; }

    public IReadOnlyList<Guid>? RoleIds { get; init; }
}

public sealed class UpdateUserRequest
{
    public string? FullName { get; init; }

    public bool? IsActive { get; init; }

    public IReadOnlyList<Guid>? RoleIds { get; init; }
}
