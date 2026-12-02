// =============================================================================
// FILE    : RoleRequests.cs
// LAYER   : WebAPI -> MultiTenants -> Contracts -> Role
// PURPOSE : HTTP request body for creating / replacing a custom role.
// =============================================================================
namespace WebAPI.MultiTenants.Contracts.Role;

public sealed class SaveRoleRequest
{
    public required string Name { get; init; }

    public string? Description { get; init; }

    public IReadOnlyList<string> Permissions { get; init; } = [];
}
