// =============================================================================
// FILE    : ChangePasswordResponseDto.cs
// LAYER   : Application -> MultiTenants -> Auth -> ChangePassword
// PURPOSE : Response returned after setting or changing a user's password.
// =============================================================================
namespace Application.MultiTenants.Auth.ChangePassword;

public sealed record ChangePasswordResponseDto(
    string Email,
    string Message);
