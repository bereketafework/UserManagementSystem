// =============================================================================
// FILE    : TenantHttpClientExtensions.cs
// LAYER   : tests -> WebApiTests -> Helpers
// PURPOSE : `client.SendAsTenantAsync(method, url, body, tenantId)` - sends a
//           request with a JWT signed by the TEST key containing `user_id`,
//           `tenant_id` and `sub_tenant_id` claims (exactly what Identity
//           Service would issue).
// WHY     : Every protected endpoint needs auth + tenant; one helper keeps
//           tests short and consistent.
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
    public static readonly Guid TestUserId = new("11111111-1111-1111-1111-111111111111");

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
        Guid? subTenantId = null)
    {
        Claim[] claims =
        [
            new Claim("user_id", TestUserId.ToString()),
            new Claim("tenant_id", tenantId.ToString()),
            new Claim("sub_tenant_id", (subTenantId ?? Guid.Empty).ToString()),
        ];

        return await SendWithClaimsAsync(client, method, url, body, claims);
    }

    // Central endpoints: a user token with the given roles (e.g. "admin") and no tenant.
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
            .. roles.Select(role => new Claim("role", role)),
        ];

        return SendWithClaimsAsync(client, method, url, body, claims);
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
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }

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
