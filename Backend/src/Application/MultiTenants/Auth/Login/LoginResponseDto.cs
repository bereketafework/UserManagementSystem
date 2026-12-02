// =============================================================================
// FILE    : LoginResponseDto.cs
// LAYER   : Application -> MultiTenants -> Auth -> Login
// PURPOSE : Response of login and of workspace selection / switching.
//           `AccessToken` holds whichever token the next step needs:
//             RequiresPasswordChange     -> password-reset token
//             RequiresWorkspaceSelection -> workspace-selection token
//             otherwise                  -> access token for CompanyName
//           The tenant id stays on the server (only inside the signed token).
// =============================================================================
using Application.MultiTenants.Role;

namespace Application.MultiTenants.Auth.Login;

public sealed record WorkspaceDto(string CompanyName);

public sealed record LoginResponseDto(
    string AccessToken,
    DateTime ExpiresAt,
    bool RequiresPasswordChange,
    bool RequiresWorkspaceSelection,
    Guid UserId,
    string? CompanyName,
    string Email,
    string FullName,
    IReadOnlyList<WorkspaceDto> Workspaces,
    IReadOnlyList<RoleSummaryDto> Roles,
    IReadOnlyList<string> Products,
    IReadOnlyList<string> Permissions,
    string Message);
