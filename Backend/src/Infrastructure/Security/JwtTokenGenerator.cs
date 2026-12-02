// =============================================================================
// FILE    : JwtTokenGenerator.cs
// LAYER   : Infrastructure -> Security
// PURPOSE : Mints HS256 JWT tokens. Every token has user_id (global account id),
//           email and token_use. Access tokens add tenant_id and a SNAPSHOT of
//           the person's products and permissions in that company, for
//           front-ends and downstream products (ERP / LMS / EMR). This service
//           itself re-checks permissions against live data on every request.
//           Repeated claims (products, permissions) serialize as a JSON array,
//           or as a plain string when there is only one value.
// =============================================================================
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Application.Abstractions.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Security;

public sealed class JwtTokenGenerator(IOptions<JwtOptions> options) : IJwtTokenGenerator
{
    public const string UserIdClaim = "user_id";
    public const string TenantIdClaim = "tenant_id";
    public const string ProductsClaim = "products";
    public const string PermissionsClaim = "permissions";
    public const string TokenUseClaim = "token_use";
    public const string AccessTokenUse = "access";
    public const string WorkspaceSelectionTokenUse = "workspace_selection";
    public const string PasswordResetTokenUse = "password_reset";

    private readonly JwtOptions _options = options.Value;

    public JwtTokenResult GenerateAccessToken(AccessTokenClaims claims)
    {
        ArgumentNullException.ThrowIfNull(claims);

        Claim[] tokenClaims =
        [
            new Claim(UserIdClaim, claims.UserId.ToString()),
            new Claim(TenantIdClaim, claims.TenantId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, claims.Email),
            new Claim(TokenUseClaim, AccessTokenUse),
            .. claims.Products.Select(product => new Claim(ProductsClaim, product)),
            .. claims.Permissions.Select(permission => new Claim(PermissionsClaim, permission)),
        ];

        return BuildToken(tokenClaims, ExpiryFrom(_options.AccessTokenExpirationMinutes));
    }

    public JwtTokenResult GenerateWorkspaceSelectionToken(Guid userId, string email)
    {
        return BuildAccountToken(userId, email, WorkspaceSelectionTokenUse, _options.WorkspaceSelectionTokenExpirationMinutes);
    }

    public JwtTokenResult GeneratePasswordResetToken(Guid userId, string email)
    {
        return BuildAccountToken(userId, email, PasswordResetTokenUse, _options.PasswordResetTokenExpirationMinutes);
    }

    private static DateTime ExpiryFrom(int minutes) => DateTime.UtcNow.AddMinutes(Math.Max(5, minutes));

    private JwtTokenResult BuildAccountToken(Guid userId, string email, string tokenUse, int expirationMinutes)
    {
        Claim[] claims =
        [
            new Claim(UserIdClaim, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(TokenUseClaim, tokenUse),
        ];

        return BuildToken(claims, ExpiryFrom(expirationMinutes));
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
