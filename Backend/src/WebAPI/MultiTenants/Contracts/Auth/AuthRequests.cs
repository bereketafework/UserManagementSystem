// =============================================================================
// FILE    : AuthRequests.cs
// LAYER   : WebAPI -> MultiTenants -> Contracts -> Auth
// PURPOSE : HTTP request bodies for sign-in, password change and workspace
//           selection. CompanyName on login is optional: without it the
//           account's only company is opened, or the client is asked to choose.
// =============================================================================
namespace WebAPI.MultiTenants.Contracts.Auth;

public sealed class LoginRequest
{
    public required string Email { get; init; }

    public required string Password { get; init; }

    public string? CompanyName { get; init; }
}

public sealed class ChangePasswordRequest
{
    public required string Email { get; init; }

    public required string CurrentPassword { get; init; }

    public required string NewPassword { get; init; }
}

public sealed class SelectWorkspaceRequest
{
    public required string CompanyName { get; init; }
}
