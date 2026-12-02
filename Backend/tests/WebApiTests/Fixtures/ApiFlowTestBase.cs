// =============================================================================
// FILE    : ApiFlowTestBase.cs
// LAYER   : tests -> WebApiTests -> Fixtures
// PURPOSE : Shared HTTP helpers for end-to-end flows through the real API:
//           company registration, sign-in / workspace selection, users, roles,
//           access and the platform-operator API, plus ProblemDetails and JWT
//           assertions.
// =============================================================================
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Abstractions.DTOs;
using Application.Abstractions.Interfaces;
using Application.Central.External.Tenant.RegisterCompany;
using Application.MultiTenants.Access;
using Application.MultiTenants.Auth.Login;
using Application.MultiTenants.Role;
using Application.MultiTenants.User;
using Domain.Central.External.Tenant;
using Infrastructure.Central.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;
using WebApiTests.Helpers;
using WebApiTests.Infrastructure;

namespace WebApiTests.Fixtures;

public abstract class ApiFlowTestBase(TestWebApplicationFactory factory) : FunctionalTestBase(factory)
{
    protected const string PublicCompanyRegisterUrl = "/user-management-service/central/public/api/v1/tenants/register";
    protected const string ProductsUrl = "/user-management-service/central/public/api/v1/products";
    protected const string OperatorTenantsUrl = "/user-management-service/central/internal/api/v1/tenants";
    protected const string LoginUrl = "/user-management-service/tenant/public/api/v1/auth/login";
    protected const string ChangePasswordUrl = "/user-management-service/tenant/public/api/v1/auth/change-password";
    protected const string WorkspacesUrl = "/user-management-service/tenant/protected/api/v1/account/workspaces";
    protected const string SelectWorkspaceUrl = "/user-management-service/tenant/protected/api/v1/account/workspaces/select";
    protected const string AccessMeUrl = "/user-management-service/tenant/protected/api/v1/access/me";
    protected const string PermissionCatalogUrl = "/user-management-service/tenant/protected/api/v1/access/permissions";
    protected const string RolesUrl = "/user-management-service/tenant/protected/api/v1/roles";
    protected const string UsersBaseUrl = "/user-management-service/tenant/protected/api/v1/users";

    protected const string InvalidCredentialsMessage = "Invalid email or password.";
    protected const string OperatorApiKey = "test-platform-operator-key";

    protected static readonly Guid AdministratorRoleId = new("0192f5d0-0000-7000-8000-000000000001");
    protected static readonly Guid MemberRoleId = new("0192f5d0-0000-7000-8000-000000000002");

    // ---- Company registration and sign-in -------------------------------------

    protected async Task<RegisterCompanyResponseDto> RegisterCompanyAsync(
        string companyName,
        string companyEmail,
        string? adminFullName = null,
        params string[] products)
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            PublicCompanyRegisterUrl,
            new { companyName, companyEmail, adminFullName, products });

        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await ReadAsync<RegisterCompanyResponseDto>(response);
    }

    protected Task<HttpResponseMessage> LoginAsync(string email, string password, string? companyName = null) =>
        Client.PostAsJsonAsync(LoginUrl, new { email, password, companyName });

    protected Task<HttpResponseMessage> ChangePasswordAsync(string email, string currentPassword, string newPassword) =>
        Client.PostAsJsonAsync(ChangePasswordUrl, new { email, currentPassword, newPassword });

    protected async Task<LoginResponseDto> LoginOkAsync(string email, string password, string? companyName = null)
    {
        HttpResponseMessage response = await LoginAsync(email, password, companyName);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await ReadAsync<LoginResponseDto>(response);
    }

    // Uses the one-time password from the person's latest email to choose a permanent password.
    protected async Task ActivateAccountAsync(string email, string password)
    {
        string otp = Factory.EmailSender.ExtractOtpFor(email);

        HttpResponseMessage changePassword = await ChangePasswordAsync(email, otp, password);
        changePassword.StatusCode.ShouldBe(HttpStatusCode.OK, await changePassword.Content.ReadAsStringAsync());
    }

    protected async Task<LoginResponseDto> ActivateAndLoginAsync(string email, string password, string? companyName = null)
    {
        await ActivateAccountAsync(email, password);

        LoginResponseDto login = await LoginOkAsync(email, password, companyName);
        login.RequiresPasswordChange.ShouldBeFalse();
        login.RequiresWorkspaceSelection.ShouldBeFalse();
        return login;
    }

    protected Task<HttpResponseMessage> SelectWorkspaceAsync(string token, string companyName) =>
        Client.SendWithBearerAsync(HttpMethod.Post, SelectWorkspaceUrl, new { companyName }, token);

    protected async Task<LoginResponseDto> SelectWorkspaceOkAsync(string token, string companyName)
    {
        HttpResponseMessage response = await SelectWorkspaceAsync(token, companyName);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await ReadAsync<LoginResponseDto>(response);
    }

    // ---- Users, roles and access ----------------------------------------------

    protected async Task<UserDto> InviteUserAsync(string token, string email, string fullName, params Guid[] roleIds)
    {
        HttpResponseMessage response = await Client.SendWithBearerAsync(
            HttpMethod.Post,
            UsersBaseUrl,
            new { email, fullName, roleIds = roleIds.Length == 0 ? null : roleIds },
            token);

        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await ReadAsync<UserDto>(response);
    }

    protected async Task<PaginatedResponseDto<UserDto>> ListUsersAsync(string token, string query = "")
    {
        HttpResponseMessage response = await Client.SendWithBearerAsync(HttpMethod.Get, UsersBaseUrl + query, null, token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await ReadAsync<PaginatedResponseDto<UserDto>>(response);
    }

    protected Task<HttpResponseMessage> CreateRoleAsync(string token, string name, params string[] permissions) =>
        Client.SendWithBearerAsync(HttpMethod.Post, RolesUrl, new { name, permissions }, token);

    protected async Task<RoleDto> CreateRoleOkAsync(string token, string name, params string[] permissions)
    {
        HttpResponseMessage response = await CreateRoleAsync(token, name, permissions);
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await ReadAsync<RoleDto>(response);
    }

    protected async Task<MyAccessDto> GetMyAccessAsync(string token)
    {
        HttpResponseMessage response = await Client.SendWithBearerAsync(HttpMethod.Get, AccessMeUrl, null, token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await ReadAsync<MyAccessDto>(response);
    }

    // ---- Platform operator --------------------------------------------------

    protected async Task<HttpResponseMessage> SendAsOperatorAsync(
        HttpMethod method,
        string url,
        object? body = null,
        string? apiKey = OperatorApiKey)
    {
        using var request = new HttpRequestMessage(method, new Uri(url, UriKind.Relative));
        if (apiKey is not null)
        {
            request.Headers.Add("X-Api-Key", apiKey);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Client.SendAsync(request);
    }

    protected static string SubscriptionPath(Guid tenantId, string productCode) =>
        $"{OperatorTenantsUrl}/{tenantId}/subscriptions/{productCode}";

    // ---- Database lookups -----------------------------------------------------

    protected async Task<Guid> GetTenantIdAsync(string companyName)
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        CentralDbContext centralDb = scope.ServiceProvider.GetRequiredService<CentralDbContext>();

        TenantEntity tenant = await centralDb.Tenants.AsNoTracking().SingleAsync(t => t.DisplayName == companyName);
        return tenant.TenantId;
    }

    protected async Task SetTenantStatusAsync(string companyName, TenantStatus status)
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        CentralDbContext centralDb = scope.ServiceProvider.GetRequiredService<CentralDbContext>();

        TenantEntity tenant = await centralDb.Tenants.SingleAsync(t => t.DisplayName == companyName);
        tenant.Status = status;
        await centralDb.SaveChangesAsync();
    }

    protected async Task<int> CountAccountsAsync(string email)
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        CentralDbContext centralDb = scope.ServiceProvider.GetRequiredService<CentralDbContext>();

        return await centralDb.UserAccounts.CountAsync(a => a.Email == email);
    }

    protected static async Task<bool> DatabaseExistsInPostgresAsync(string databaseName)
    {
        IConfigurationRoot config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.Test.json")
            .AddEnvironmentVariables()
            .Build();

        IConfigurationSection tenantConfig = config.GetSection("TenantDatabase");
        string adminConn =
            $"Host={tenantConfig["Host"]};Port={tenantConfig["Port"]};Username={tenantConfig["Username"]};Password={tenantConfig["Password"]};Database=postgres";

        await using var conn = new NpgsqlConnection(adminConn);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", conn);
        cmd.Parameters.AddWithValue("name", databaseName);

        object? result = await cmd.ExecuteScalarAsync();
        return result is not null;
    }

    // ---- Assertions -----------------------------------------------------------

    protected static void ShouldNameCompanyButNotTenantId(EmailMessage email, string companyName, Guid tenantId)
    {
        email.PlainTextBody.ShouldContain(companyName);
        email.HtmlBody.ShouldContain(companyName);

        string[] parts = [email.Subject, email.HtmlBody, email.PlainTextBody];
        foreach (string part in parts)
        {
            part.ShouldNotContain(tenantId.ToString());
            part.ShouldNotContain(tenantId.ToString("N", CultureInfo.InvariantCulture));
        }
    }

    protected static string? ClaimValue(string token, string claimType) =>
        new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.FirstOrDefault(c => c.Type == claimType)?.Value;

    protected static IReadOnlyList<string> ClaimValues(string token, string claimType) =>
    [
        .. new JwtSecurityTokenHandler().ReadJwtToken(token).Claims
            .Where(c => c.Type == claimType)
            .Select(c => c.Value)
            .Order(StringComparer.Ordinal),
    ];

    protected static Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<JsonElement>(JsonTestOptions.Default);

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
        where T : class
    {
        T? value = await response.Content.ReadFromJsonAsync<T>(JsonTestOptions.Default);
        return value.ShouldNotBeNull();
    }

    protected static T As<T>(JsonElement json)
        where T : class =>
        json.Deserialize<T>(JsonTestOptions.Default).ShouldNotBeNull();

    protected static IEnumerable<string> PropertyNames(JsonElement json) =>
        json.EnumerateObject().Select(p => p.Name);

    protected static async Task ShouldBeProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedErrorCode,
        string? expectedDetail = null,
        string? because = null)
    {
        response.StatusCode.ShouldBe(expectedStatus, because);

        JsonElement problem = await ReadJsonAsync(response);
        problem.GetProperty("errorCode").GetString().ShouldBe(expectedErrorCode, because);

        if (expectedDetail is not null)
        {
            problem.GetProperty("detail").GetString().ShouldBe(expectedDetail, because);
        }
    }

    protected static async Task ShouldHaveValidationErrorAsync(HttpResponseMessage response, string propertyName, string message)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        JsonElement problem = await ReadJsonAsync(response);
        problem.GetProperty("errorCode").GetString().ShouldBe("validation_error");
        problem.GetProperty("errors").TryGetProperty(propertyName, out JsonElement messages)
            .ShouldBeTrue($"errors should contain '{propertyName}'");
        messages.EnumerateArray().Select(m => m.GetString()).ShouldContain(message);
    }
}
