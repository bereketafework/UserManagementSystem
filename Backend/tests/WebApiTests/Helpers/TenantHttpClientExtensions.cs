// =============================================================================
// FILE    : TenantHttpClientExtensions.cs
// LAYER   : tests -> WebApiTests -> Helpers
// PURPOSE : HTTP client helpers for minting signed test JWTs and sending
//           Bearer-authenticated requests:
//             SendAsTenantAsync   - token WITH a `tenant_id` claim (the only
//                                   place a protected request's tenant comes from)
//             SendWithRolesAsync  - token WITHOUT a `tenant_id` claim
//             SendWithBearerAsync - any token, e.g. one returned by /auth/login
//           The body is sent as JSON, or as-is when it already is an
//           HttpContent (e.g. MultipartFormDataContent for file uploads).
// =============================================================================
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace WebApiTests.Helpers;

public static class TenantHttpClientExtensions
{
    // Personas seeded into every company made by FunctionalTestBase.CreateTenantAsync.
    public const string AdminPersona = "tenant_admin";
    public const string MemberPersona = "user";
    public const string TestUserEmail = "test.admin@example.com";
    public const string TestMemberEmail = "test.member@example.com";

    public static readonly Guid TestUserId = new("11111111-1111-1111-1111-111111111111");
    public static readonly Guid TestMemberUserId = new("22222222-2222-2222-2222-222222222222");

    private static readonly IConfiguration Configuration = new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile("appsettings.Test.json", optional: false)
        .AddEnvironmentVariables()
        .Build();

    public static async Task<HttpResponseMessage> SendAsTenantAsync(
        this HttpClient client,
        HttpMethod method,
        string url,
        object? body,
        Guid tenantId,
        string persona = AdminPersona)
    {
        // The permissions come from the persona's roles in the tenant database, not from the token.
        Guid userId = persona == AdminPersona ? TestUserId : TestMemberUserId;
        Claim[] claims =
        [
            new Claim("user_id", userId.ToString()),
            new Claim("tenant_id", tenantId.ToString()),
            new Claim("token_use", "access"),
        ];

        return await SendWithClaimsAsync(client, method, url, body, claims);
    }

    // The token has no `tenant_id` claim, so protected tenant endpoints must refuse it.
    public static Task<HttpResponseMessage> SendWithRolesAsync(
        this HttpClient client,
        HttpMethod method,
        string url,
        object? body,
        params string[] roles)
    {
        Claim[] claims =
        [
            new Claim("user_id", TestUserId.ToString()),
            new Claim("token_use", "access"),
            .. roles.Select(role => new Claim("role", role)),
        ];

        return SendWithClaimsAsync(client, method, url, body, claims);
    }

    public static async Task<HttpResponseMessage> SendWithBearerAsync(
        this HttpClient client,
        HttpMethod method,
        string url,
        object? body,
        string token)
    {
        using var request = new HttpRequestMessage(method, new Uri(url, UriKind.Relative));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (body is not null)
        {
            request.Content = ToContent(body);
        }

        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> SendWithClaimsAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        object? body,
        Claim[] claims)
    {
        using var request = new HttpRequestMessage(method, new Uri(url, UriKind.Relative));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", GenerateJwt(claims));

        if (body is not null)
        {
            request.Content = ToContent(body);
        }

        return await client.SendAsync(request);
    }

    // An HttpContent body (e.g. MultipartFormDataContent for file uploads) is sent as-is; anything else as JSON.
    private static HttpContent ToContent(object body) => body as HttpContent ?? JsonContent.Create(body);

    private static string GenerateJwt(Claim[] claims)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            Configuration["Jwt:SecretKey"] ?? throw new InvalidOperationException("Jwt:SecretKey not configured")));

        var token = new JwtSecurityToken(
            issuer: Configuration["Jwt:Issuer"],
            audience: Configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
