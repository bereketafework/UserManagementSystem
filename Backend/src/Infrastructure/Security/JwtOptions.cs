// =============================================================================
// FILE    : JwtOptions.cs
// LAYER   : Infrastructure -> Security
// PURPOSE : Strongly-typed JWT configuration bound from the "Jwt" section.
// =============================================================================
namespace Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    public string SecretKey { get; init; } = string.Empty;

    public int AccessTokenExpirationMinutes { get; init; } = 60;

    public int PasswordResetTokenExpirationMinutes { get; init; } = 15;

    // Lifetime of the token that only lets a signed-in account pick a company.
    public int WorkspaceSelectionTokenExpirationMinutes { get; init; } = 10;
}
