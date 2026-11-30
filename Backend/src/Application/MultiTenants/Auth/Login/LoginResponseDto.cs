// =============================================================================
// FILE    : LoginResponseDto.cs
// LAYER   : Application -> MultiTenants -> Auth -> Login
// PURPOSE : Response returned after tenant user login. The tenant id stays on
//           the server (it travels only inside the signed access token).
// =============================================================================
using Domain.MultiTenants.User;

namespace Application.MultiTenants.Auth.Login;

public sealed record LoginResponseDto(
    string AccessToken,
    DateTime ExpiresAt,
    bool RequiresPasswordChange,
    Guid UserId,
    string CompanyName,
    string Email,
    string FullName,
    UserRole Role,
    string Message);
