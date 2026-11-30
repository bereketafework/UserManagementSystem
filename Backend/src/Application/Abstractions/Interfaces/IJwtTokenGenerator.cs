// =============================================================================
// FILE    : IJwtTokenGenerator.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Generates access and password-reset JWT tokens for tenant users.
// IMPL    : Infrastructure/Security/JwtTokenGenerator.cs
// =============================================================================
using Domain.MultiTenants.User;

namespace Application.Abstractions.Interfaces;

public sealed record JwtTokenResult(string AccessToken, DateTime ExpiresAt);

public interface IJwtTokenGenerator
{
    JwtTokenResult GenerateAccessToken(Guid userId, Guid tenantId, string email, UserRole role);

    JwtTokenResult GeneratePasswordResetToken(Guid userId, Guid tenantId, string email);
}
