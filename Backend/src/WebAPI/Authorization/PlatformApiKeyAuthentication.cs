// =============================================================================
// FILE    : PlatformApiKeyAuthentication.cs
// LAYER   : WebAPI -> Authorization
// PURPOSE : Authenticates the platform operator (or a billing service) on the
//           internal subscription API with the `X-Api-Key` header, compared in
//           constant time with configuration "PlatformOperator:ApiKey".
// SAFETY  : An empty key or the "CHANGE_ME" placeholder disables the API
//           (every request gets 401), so a missing setting never opens it.
// =============================================================================
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace WebAPI.Authorization;

public sealed class PlatformOperatorOptions
{
    public const string SectionName = "PlatformOperator";

    public string ApiKey { get; init; } = string.Empty;
}

public sealed class PlatformApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<PlatformOperatorOptions> operatorOptions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "PlatformApiKey";
    public const string HeaderName = "X-Api-Key";

    private const string Placeholder = "CHANGE_ME";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? provided = Request.Headers[HeaderName];
        if (string.IsNullOrEmpty(provided))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        string expected = operatorOptions.Value.ApiKey;
        if (string.IsNullOrWhiteSpace(expected) || string.Equals(expected, Placeholder, StringComparison.Ordinal))
        {
            return Task.FromResult(AuthenticateResult.Fail("The platform operator API is not configured."));
        }

        bool matches = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(provided),
            Encoding.UTF8.GetBytes(expected));

        if (!matches)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "platform-operator")], SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
