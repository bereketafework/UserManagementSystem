// =============================================================================
// FILE    : JwtTokenGenerator.cs
// LAYER   : Infrastructure -> Security
// PURPOSE : Mints HS256 JWT tokens carrying user_id, tenant_id, role, email,
//           and token_use ("access" vs "password_reset") claims.
// =============================================================================
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Application.Abstractions.Interfaces;
using Domain.MultiTenants.User;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Security;

public sealed class JwtTokenGenerator(IOptions<JwtOptions> options) : IJwtTokenGenerator
{
    public const string TokenUseClaim = "token_use";
    public const string AccessTokenUse = "access";
    public const string PasswordResetTokenUse = "password_reset";
    public const string TenantAdminRoleName = "tenant_admin";
    public const string TenantMemberRoleName = "user";

    private readonly JwtOptions _options = options.Value;

    public JwtTokenResult GenerateAccessToken(Guid userId, Guid tenantId, string email, UserRole role)
    {
        string roleName = role == UserRole.Admin ? TenantAdminRoleName : TenantMemberRoleName;
        DateTime expiresAt = DateTime.UtcNow.AddMinutes(Math.Max(5, _options.AccessTokenExpirationMinutes));

        Claim[] claims =
        [
            new Claim("user_id", userId.ToString()),
            new Claim("tenant_id", tenantId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim("role", roleName),
            new Claim(TokenUseClaim, AccessTokenUse),
        ];

        return BuildToken(claims, expiresAt);
    }

    public JwtTokenResult GeneratePasswordResetToken(Guid userId, Guid tenantId, string email)
    {
        DateTime expiresAt = DateTime.UtcNow.AddMinutes(Math.Max(5, _options.PasswordResetTokenExpirationMinutes));

        Claim[] claims =
        [
            new Claim("user_id", userId.ToString()),
            new Claim("tenant_id", tenantId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(TokenUseClaim, PasswordResetTokenUse),
        ];

        return BuildToken(claims, expiresAt);
    }

    private JwtTokenResult BuildToken(Claim[] claims, DateTime expiresAt)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(_options.SecretKey);
        var signingKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        string encoded = new JwtSecurityTokenHandler().WriteToken(token);
        return new JwtTokenResult(encoded, expiresAt);
    }
}
