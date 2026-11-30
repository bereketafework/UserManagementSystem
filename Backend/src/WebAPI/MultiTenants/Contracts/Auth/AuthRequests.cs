// =============================================================================
// FILE    : AuthRequests.cs
// LAYER   : WebAPI -> MultiTenants -> Contracts -> Auth
// PURPOSE : HTTP request contracts for tenant login and OTP/password change.
//           The company is identified by its name (no tenant id).
// =============================================================================
namespace WebAPI.MultiTenants.Contracts.Auth;

public sealed class LoginRequest
{
    public required string CompanyName { get; init; }

    public required string Email { get; init; }

    public required string Password { get; init; }
}

public sealed class ChangePasswordRequest
{
    public required string CompanyName { get; init; }

    public required string Email { get; init; }

    public required string CurrentPassword { get; init; }

    public required string NewPassword { get; init; }
}
