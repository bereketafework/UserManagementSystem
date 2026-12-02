// =============================================================================
// FILE    : IJwtTokenGenerator.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Mints the three token kinds (claim `token_use`):
//             access              - signed in to ONE company (tenant_id) with a
//                                   snapshot of products + permissions
//             workspace_selection - password verified, company not chosen yet
//             password_reset      - one-time password verified, the account
//                                   must choose a password first
// IMPL    : Infrastructure/Security/JwtTokenGenerator.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public sealed record JwtTokenResult(string AccessToken, DateTime ExpiresAt);

public sealed record AccessTokenClaims(
    Guid UserId,
    Guid TenantId,
    string Email,
    IReadOnlyCollection<string> Products,
    IReadOnlyCollection<string> Permissions);

public interface IJwtTokenGenerator
{
    JwtTokenResult GenerateAccessToken(AccessTokenClaims claims);

    JwtTokenResult GenerateWorkspaceSelectionToken(Guid userId, string email);

    JwtTokenResult GeneratePasswordResetToken(Guid userId, string email);
}
