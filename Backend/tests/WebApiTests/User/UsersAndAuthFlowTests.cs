// =============================================================================
// FILE    : UsersAndAuthFlowTests.cs
// LAYER   : tests -> WebApiTests -> User   (end-to-end API tests with PostgreSQL)
// PURPOSE : Verifies the complete multi-tenant company + user management flow.
//           Clients never send or receive a tenant id:
//             - Public company registration -> creates <CompanyName>Db and
//               emails an OTP that names the company (never the tenant id)
//             - Login / change-password identify the company by NAME (trimmed,
//               case-insensitive); unknown or inactive company, unknown email
//               and wrong password all fail with the same generic 401
//             - Protected /users endpoints take the tenant ONLY from the JWT
//               `tenant_id` claim; ?tenantId= / X-Tenant-Id are ignored, so a
//               company A token only ever reaches company A's users
//             - The old /tenants/{tenantId}/... routes, the tenants admin API
//               and the workspace lookup are gone (404)
//             - Tokens without a valid tenant_id claim and password-reset
//               tokens are refused (403)
//             - User CRUD, resend OTP and RBAC (tenant_admin vs user)
// =============================================================================
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Abstractions.DTOs;
using Application.Abstractions.Interfaces;
using Application.Central.External.Tenant.RegisterCompany;
using Application.MultiTenants.Auth.ChangePassword;
using Application.MultiTenants.Auth.Login;
using Application.MultiTenants.User;
using Domain.Central.External.Tenant;
using Domain.MultiTenants.User;
using Infrastructure.Central.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;
using WebApiTests.Fixtures;
using WebApiTests.Helpers;
using WebApiTests.Infrastructure;

namespace WebApiTests.User;

public sealed class UsersAndAuthFlowTests(TestWebApplicationFactory factory) : FunctionalTestBase(factory)
{
    private const string PublicCompanyRegisterUrl = "/user-management-service/central/public/api/v1/tenants/register";
    private const string LoginUrl = "/user-management-service/tenant/public/api/v1/auth/login";
    private const string ChangePasswordUrl = "/user-management-service/tenant/public/api/v1/auth/change-password";
    private const string UsersBaseUrl = "/user-management-service/tenant/protected/api/v1/users";

    private const string InvalidCredentialsMessage = "Invalid company name, email or password.";
    private const string InvalidOneTimePasswordMessage = "Invalid email or one-time password.";
    private const string TenantAdminRole = "tenant_admin";
    private const string TenantMemberRole = "user";
    private const string MemberRole = "Member";

    private const string AlphaCompany = "Alpha Solutions";
    private const string AlphaAdmin = "admin@alpha.com";
    private const string AlphaPassword = "AlphaPass@2026";
    private const string BetaCompany = "Beta Holdings";
    private const string BetaAdmin = "admin@beta.com";
    private const string BetaPassword = "BetaPass@2026";

    private static readonly string[] RegisterCompanyResponseProperties = ["companyName", "adminEmail", "message"];

    private static readonly string[] LoginResponseProperties =
    [
        "accessToken", "expiresAt", "requiresPasswordChange", "userId", "companyName", "email", "fullName", "role", "message",
    ];

    private static readonly string[] ChangePasswordResponseProperties = ["email", "message"];

    [Fact]
    public async Task FullCompanyAndUserOnboardingFlow_UsesCompanyNameAndNeverExposesTenantId()
    {
        const string company = "Bereket Tech";
        const string owner = "owner@berekettech.com";
        const string member = "user1@berekettech.com";
        const string secondAdmin = "user2@berekettech.com";

        // 1. Public company registration (no auth): 201 with only companyName / adminEmail / message.
        HttpResponseMessage registerResponse = await Client.PostAsJsonAsync(
            PublicCompanyRegisterUrl,
            new { companyName = company, companyEmail = owner, adminFullName = "Bereket Afework", defaultLocale = "en-US" });
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        registerResponse.Headers.Location.ShouldBeNull();
        JsonElement registerJson = await ReadJsonAsync(registerResponse);
        PropertyNames(registerJson).ShouldBe(RegisterCompanyResponseProperties, ignoreOrder: true);
        RegisterCompanyResponseDto registered = As<RegisterCompanyResponseDto>(registerJson);
        registered.CompanyName.ShouldBe(company);
        registered.AdminEmail.ShouldBe(owner);
        registered.Message.ShouldNotBeNullOrWhiteSpace();

        // PostgreSQL actually created BereketTechDb; the tenant id stays on the server.
        (await DatabaseExistsInPostgresAsync("BereketTechDb")).ShouldBeTrue();
        Guid tenantId = await GetTenantIdAsync(company);

        // 2. The OTP email names the company (to sign in with) but never the tenant id.
        EmailMessage adminEmail = Factory.EmailSender.FindLastFor(owner).ShouldNotBeNull();
        ShouldNameCompanyButNotTenantId(adminEmail, company, tenantId);
        string adminOtp = Factory.EmailSender.ExtractOtpFor(owner);

        // 3. Logging in with the OTP returns requiresPasswordChange=true and a restricted token.
        HttpResponseMessage otpLoginResponse = await LoginAsync(company, owner, adminOtp);
        otpLoginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonElement otpLoginJson = await ReadJsonAsync(otpLoginResponse);
        PropertyNames(otpLoginJson).ShouldBe(LoginResponseProperties, ignoreOrder: true);
        LoginResponseDto otpLogin = As<LoginResponseDto>(otpLoginJson);
        otpLogin.RequiresPasswordChange.ShouldBeTrue();
        otpLogin.CompanyName.ShouldBe(company);
        ClaimValue(otpLogin.AccessToken, "token_use").ShouldBe("password_reset");

        // The password-reset token must NOT be accepted by the protected user endpoints.
        HttpResponseMessage blockedCreate = await Client.SendWithBearerAsync(
            HttpMethod.Post,
            UsersBaseUrl,
            new { email = "blocked@berekettech.com", fullName = "Blocked", role = MemberRole },
            otpLogin.AccessToken);
        blockedCreate.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 4. The admin sets a permanent password with the company name + OTP.
        const string adminPassword = "AdminPassword@2026";
        HttpResponseMessage changePasswordResponse = await ChangePasswordAsync(company, owner, adminOtp, adminPassword);
        changePasswordResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonElement changePasswordJson = await ReadJsonAsync(changePasswordResponse);
        PropertyNames(changePasswordJson).ShouldBe(ChangePasswordResponseProperties, ignoreOrder: true);
        As<ChangePasswordResponseDto>(changePasswordJson).Email.ShouldBe(owner);

        // The OTP is single use.
        HttpResponseMessage reusedOtp = await LoginAsync(company, owner, adminOtp);
        await ShouldBeProblemAsync(reusedOtp, HttpStatusCode.Unauthorized, "unauthorized", InvalidCredentialsMessage);

        // 5. Login with the permanent password -> full access token; the tenant id travels only inside it.
        HttpResponseMessage loginResponse = await LoginAsync(company, owner, adminPassword);
        loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonElement loginJson = await ReadJsonAsync(loginResponse);
        PropertyNames(loginJson).ShouldBe(LoginResponseProperties, ignoreOrder: true);
        LoginResponseDto adminLogin = As<LoginResponseDto>(loginJson);
        adminLogin.RequiresPasswordChange.ShouldBeFalse();
        adminLogin.Role.ShouldBe(UserRole.Admin);
        adminLogin.CompanyName.ShouldBe(company);
        adminLogin.Email.ShouldBe(owner);
        adminLogin.FullName.ShouldBe("Bereket Afework");
        ClaimValue(adminLogin.AccessToken, "tenant_id").ShouldBe(tenantId.ToString());
        ClaimValue(adminLogin.AccessToken, "role").ShouldBe(TenantAdminRole);
        ClaimValue(adminLogin.AccessToken, "token_use").ShouldBe("access");
        ClaimValue(adminLogin.AccessToken, "sub_tenant_id").ShouldBeNull();

        // 6. The admin invites users - no tenant id anywhere in the request or the response.
        HttpResponseMessage inviteResponse = await Client.SendWithBearerAsync(
            HttpMethod.Post,
            UsersBaseUrl,
            new { email = member, fullName = "User One", role = MemberRole },
            adminLogin.AccessToken);
        inviteResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        JsonElement invitedJson = await ReadJsonAsync(inviteResponse);
        invitedJson.TryGetProperty("tenantId", out _).ShouldBeFalse();
        UserDto user1 = As<UserDto>(invitedJson);
        user1.Email.ShouldBe(member);
        user1.Role.ShouldBe(UserRole.Member);
        user1.MustChangePassword.ShouldBeTrue();
        inviteResponse.Headers.Location.ShouldNotBeNull().ToString().ShouldEndWith($"/users/{user1.Id}");

        UserDto user2 = await InviteUserAsync(adminLogin.AccessToken, secondAdmin, "User Two", "Admin");
        user2.Role.ShouldBe(UserRole.Admin);

        // 7. The invitation email names the company to sign in with, not the tenant id.
        EmailMessage memberEmail = Factory.EmailSender.FindLastFor(member).ShouldNotBeNull();
        ShouldNameCompanyButNotTenantId(memberEmail, company, tenantId);
        string memberOtp = Factory.EmailSender.ExtractOtpFor(member);

        // 8. The invited member sets a password with the company name and signs in.
        const string memberPassword = "MemberPassword@2026";
        HttpResponseMessage memberChangePassword = await ChangePasswordAsync(company, member, memberOtp, memberPassword);
        memberChangePassword.StatusCode.ShouldBe(HttpStatusCode.OK);

        HttpResponseMessage memberLoginResponse = await LoginAsync(company, member, memberPassword);
        memberLoginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        LoginResponseDto memberLogin = await ReadAsync<LoginResponseDto>(memberLoginResponse);
        memberLogin.RequiresPasswordChange.ShouldBeFalse();
        memberLogin.Role.ShouldBe(UserRole.Member);
        memberLogin.UserId.ShouldBe(user1.Id);
        ClaimValue(memberLogin.AccessToken, "role").ShouldBe(TenantMemberRole);
        ClaimValue(memberLogin.AccessToken, "tenant_id").ShouldBe(tenantId.ToString());

        // 9. A member can read their profile and the company directory...
        HttpResponseMessage meResponse = await Client.SendWithBearerAsync(
            HttpMethod.Get, $"{UsersBaseUrl}/me", null, memberLogin.AccessToken);
        meResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        UserDto me = await ReadAsync<UserDto>(meResponse);
        me.Id.ShouldBe(user1.Id);
        me.MustChangePassword.ShouldBeFalse();

        PaginatedResponseDto<UserDto> memberView = await ListUsersAsync(memberLogin.AccessToken);
        memberView.TotalCount.ShouldBe(3);
        memberView.Items.Select(u => u.Email).ShouldBe([owner, member, secondAdmin], ignoreOrder: true);

        // ...but cannot manage users (admin-only endpoints -> 403).
        HttpResponseMessage memberInvite = await Client.SendWithBearerAsync(
            HttpMethod.Post,
            UsersBaseUrl,
            new { email = "unauthorized@berekettech.com", fullName = "No", role = MemberRole },
            memberLogin.AccessToken);
        memberInvite.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        HttpResponseMessage memberUpdate = await Client.SendWithBearerAsync(
            HttpMethod.Patch, $"{UsersBaseUrl}/{user2.Id}", new { isActive = false }, memberLogin.AccessToken);
        memberUpdate.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        HttpResponseMessage memberDelete = await Client.SendWithBearerAsync(
            HttpMethod.Delete, $"{UsersBaseUrl}/{user2.Id}", null, memberLogin.AccessToken);
        memberDelete.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        HttpResponseMessage memberResend = await Client.SendWithBearerAsync(
            HttpMethod.Post, $"{UsersBaseUrl}/{user2.Id}/resend-otp", null, memberLogin.AccessToken);
        memberResend.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 10. The admin lists the same three users; no user carries a tenant id.
        HttpResponseMessage adminListResponse = await Client.SendWithBearerAsync(
            HttpMethod.Get, UsersBaseUrl, null, adminLogin.AccessToken);
        adminListResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonElement adminListJson = await ReadJsonAsync(adminListResponse);
        adminListJson.GetProperty("items").EnumerateArray()
            .Select(u => u.TryGetProperty("tenantId", out _))
            .ShouldAllBe(hasTenantId => !hasTenantId);
        PaginatedResponseDto<UserDto> adminView = As<PaginatedResponseDto<UserDto>>(adminListJson);
        adminView.TotalCount.ShouldBe(3);
        adminView.Items.Select(u => u.Id).ShouldBe([adminLogin.UserId, user1.Id, user2.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task CompanyName_IsCaseInsensitiveAndTrimmed_AtChangePasswordAndLogin()
    {
        await RegisterCompanyPublicAsync(AlphaCompany, AlphaAdmin);
        string otp = Factory.EmailSender.ExtractOtpFor(AlphaAdmin);

        HttpResponseMessage changePassword = await ChangePasswordAsync("alpha solutions", AlphaAdmin, otp, AlphaPassword);
        changePassword.StatusCode.ShouldBe(HttpStatusCode.OK);

        string[] spellings = [AlphaCompany, "ALPHA SOLUTIONS", "  aLpHa SoLuTiOnS  "];
        foreach (string spelling in spellings)
        {
            HttpResponseMessage response = await LoginAsync(spelling, AlphaAdmin, AlphaPassword);
            response.StatusCode.ShouldBe(HttpStatusCode.OK, $"company name '{spelling}'");

            // The response always carries the registered spelling of the company name.
            LoginResponseDto login = await ReadAsync<LoginResponseDto>(response);
            login.CompanyName.ShouldBe(AlphaCompany);
        }
    }

    [Fact]
    public async Task UnknownCompanyEmailOrPassword_AllFailWithTheSameGenericUnauthorized()
    {
        const string company = "Gamma Corp";
        const string admin = "owner@gamma.com";
        const string password = "GammaPass@2026";
        const string newPassword = "NewGammaPass@2026";

        await RegisterCompanyPublicAsync(company, admin);
        await ActivateAndLoginAsync(company, admin, password);
        await RegisterCompanyPublicAsync("Other Co", "owner@otherco.com");

        (string Scenario, HttpResponseMessage Response)[] failures =
        [
            ("login: unknown company", await LoginAsync("No Such Company", admin, password)),
            ("login: unknown email", await LoginAsync(company, "nobody@gamma.com", password)),
            ("login: wrong password", await LoginAsync(company, admin, "WrongPassword@2026")),
            ("login: real user of another company", await LoginAsync("Other Co", admin, password)),
            ("change-password: unknown company", await ChangePasswordAsync("No Such Company", admin, password, newPassword)),
            ("change-password: unknown email", await ChangePasswordAsync(company, "nobody@gamma.com", password, newPassword)),
        ];

        foreach ((string scenario, HttpResponseMessage response) in failures)
        {
            await ShouldBeProblemAsync(
                response, HttpStatusCode.Unauthorized, "unauthorized", InvalidCredentialsMessage, scenario);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankCompanyName_ReturnsValidationProblem(string companyName)
    {
        HttpResponseMessage login = await LoginAsync(companyName, "someone@example.com", "Whatever@2026");
        await ShouldHaveValidationErrorAsync(login, "CompanyName", "Company name is required.");

        HttpResponseMessage changePassword = await ChangePasswordAsync(
            companyName, "someone@example.com", "Whatever@2026", "NewPassword@2026");
        await ShouldHaveValidationErrorAsync(changePassword, "CompanyName", "Company name is required.");

        // Leaving companyName out of the body altogether is rejected as well (by JSON model binding,
        // because the request contract marks it `required`).
        HttpResponseMessage withoutCompany = await Client.PostAsJsonAsync(
            LoginUrl, new { email = "someone@example.com", password = "Whatever@2026" });
        withoutCompany.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task InactiveCompany_CannotSignIn_AndItsExistingTokensAreRefused()
    {
        const string company = "Dormant Co";
        const string admin = "owner@dormant.com";
        const string password = "DormantPass@2026";

        await RegisterCompanyPublicAsync(company, admin);
        LoginResponseDto login = await ActivateAndLoginAsync(company, admin, password);

        TenantStatus[] inactiveStatuses = [TenantStatus.Pending, TenantStatus.Suspended, TenantStatus.Deactivated];
        foreach (TenantStatus status in inactiveStatuses)
        {
            await SetTenantStatusAsync(company, status);

            // Same answer as an unknown company, so sign-in cannot reveal which companies exist.
            HttpResponseMessage signIn = await LoginAsync(company, admin, password);
            await ShouldBeProblemAsync(
                signIn, HttpStatusCode.Unauthorized, "unauthorized", InvalidCredentialsMessage, $"login while {status}");

            HttpResponseMessage list = await Client.SendWithBearerAsync(HttpMethod.Get, UsersBaseUrl, null, login.AccessToken);
            await ShouldBeProblemAsync(list, HttpStatusCode.Forbidden, "forbidden", because: $"token while {status}");
        }

        await SetTenantStatusAsync(company, TenantStatus.Active);

        (await LoginAsync(company, admin, password)).StatusCode.ShouldBe(HttpStatusCode.OK);
        HttpResponseMessage reactivated = await Client.SendWithBearerAsync(HttpMethod.Get, UsersBaseUrl, null, login.AccessToken);
        reactivated.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CompanyToken_OnlyReachesItsOwnUsers_EvenWhenAnotherTenantIdIsSent()
    {
        const string betaStaffEmail = "staff@beta.com";
        const string intruderEmail = "intruder@beta.com";

        await RegisterCompanyPublicAsync(AlphaCompany, AlphaAdmin);
        await RegisterCompanyPublicAsync(BetaCompany, BetaAdmin);
        LoginResponseDto alpha = await ActivateAndLoginAsync(AlphaCompany, AlphaAdmin, AlphaPassword);
        LoginResponseDto beta = await ActivateAndLoginAsync(BetaCompany, BetaAdmin, BetaPassword);
        UserDto betaStaff = await InviteUserAsync(beta.AccessToken, betaStaffEmail, "Beta Staff");

        Guid alphaTenantId = await GetTenantIdAsync(AlphaCompany);
        Guid betaTenantId = await GetTenantIdAsync(BetaCompany);

        // Listing with Beta's id in ?tenantId=, ?tenant_id=, X-Tenant-Id and X-Sub-Tenant-Id still lists Alpha only.
        HttpResponseMessage spoofedList = await SendWithSpoofedTenantAsync(
            HttpMethod.Get, UsersBaseUrl, null, alpha.AccessToken, betaTenantId);
        spoofedList.StatusCode.ShouldBe(HttpStatusCode.OK);
        PaginatedResponseDto<UserDto> alphaView = await ReadAsync<PaginatedResponseDto<UserDto>>(spoofedList);
        alphaView.TotalCount.ShouldBe(1);
        alphaView.Items.Select(u => u.Email).ShouldBe([AlphaAdmin], ignoreOrder: true);

        // Beta's user cannot be read, changed, deleted or sent a new OTP with Alpha's token.
        (HttpMethod Method, string Url, object? Body)[] betaUserRequests =
        [
            (HttpMethod.Get, $"{UsersBaseUrl}/{betaStaff.Id}", null),
            (HttpMethod.Patch, $"{UsersBaseUrl}/{betaStaff.Id}", new { fullName = "Hijacked", isActive = false }),
            (HttpMethod.Delete, $"{UsersBaseUrl}/{betaStaff.Id}", null),
            (HttpMethod.Post, $"{UsersBaseUrl}/{betaStaff.Id}/resend-otp", null),
        ];

        foreach ((HttpMethod method, string url, object? body) in betaUserRequests)
        {
            HttpResponseMessage response = await SendWithSpoofedTenantAsync(method, url, body, alpha.AccessToken, betaTenantId);
            await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "not_found", because: $"{method} {url}");
        }

        // A user created while "pointing" at Beta lands in Alpha's database.
        HttpResponseMessage spoofedCreate = await SendWithSpoofedTenantAsync(
            HttpMethod.Post,
            UsersBaseUrl,
            new { email = intruderEmail, fullName = "Intruder", role = MemberRole },
            alpha.AccessToken,
            betaTenantId);
        spoofedCreate.StatusCode.ShouldBe(HttpStatusCode.Created);

        PaginatedResponseDto<UserDto> alphaAfter = await ListUsersAsync(alpha.AccessToken);
        alphaAfter.Items.Select(u => u.Email).ShouldBe([AlphaAdmin, intruderEmail], ignoreOrder: true);

        PaginatedResponseDto<UserDto> betaAfter = await ListUsersAsync(beta.AccessToken);
        betaAfter.Items.Select(u => u.Email).ShouldBe([BetaAdmin, betaStaffEmail], ignoreOrder: true);

        HttpResponseMessage betaStaffResponse = await Client.SendWithBearerAsync(
            HttpMethod.Get, $"{UsersBaseUrl}/{betaStaff.Id}", null, beta.AccessToken);
        betaStaffResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        UserDto betaStaffAfter = await ReadAsync<UserDto>(betaStaffResponse);
        betaStaffAfter.FullName.ShouldBe("Beta Staff");
        betaStaffAfter.IsActive.ShouldBeTrue();

        // Sign-in ignores tenant ids too: the company name alone picks the workspace.
        HttpResponseMessage spoofedLogin = await SendWithSpoofedTenantAsync(
            HttpMethod.Post,
            LoginUrl,
            new { companyName = AlphaCompany, email = AlphaAdmin, password = AlphaPassword },
            token: null,
            betaTenantId);
        spoofedLogin.StatusCode.ShouldBe(HttpStatusCode.OK);
        LoginResponseDto alphaLogin = await ReadAsync<LoginResponseDto>(spoofedLogin);
        alphaLogin.CompanyName.ShouldBe(AlphaCompany);
        ClaimValue(alphaLogin.AccessToken, "tenant_id").ShouldBe(alphaTenantId.ToString());

        // Alpha's credentials are worthless against Beta's company name.
        HttpResponseMessage crossLogin = await LoginAsync(BetaCompany, AlphaAdmin, AlphaPassword);
        await ShouldBeProblemAsync(crossLogin, HttpStatusCode.Unauthorized, "unauthorized", InvalidCredentialsMessage);
    }

    [Fact]
    public async Task RemovedTenantIdRoutesAndTenantAdminApi_ReturnNotFound()
    {
        Guid tenantId = await CreateTenantAsync();

        // Sanity check: the same token is accepted by the current users route.
        HttpResponseMessage current = await Client.SendAsTenantAsync(HttpMethod.Get, UsersBaseUrl, null, tenantId);
        current.StatusCode.ShouldBe(HttpStatusCode.OK);

        (HttpMethod Method, string Url)[] removedEndpoints =
        [
            (HttpMethod.Get, $"/user-management-service/tenant/protected/api/v1/tenants/{tenantId}/users"),
            (HttpMethod.Post, $"/user-management-service/tenant/protected/api/v1/tenants/{tenantId}/users"),
            (HttpMethod.Get, $"/user-management-service/tenant/protected/api/v1/tenants/{tenantId}/users/me"),
            (HttpMethod.Post, $"/user-management-service/tenant/public/api/v1/tenants/{tenantId}/auth/login"),
            (HttpMethod.Post, $"/user-management-service/tenant/public/api/v1/tenants/{tenantId}/auth/change-password"),
            (HttpMethod.Get, "/user-management-service/central/protected/api/v1/tenants"),
            (HttpMethod.Post, "/user-management-service/central/protected/api/v1/tenants"),
            (HttpMethod.Get, $"/user-management-service/central/protected/api/v1/tenants/{tenantId}"),
            (HttpMethod.Patch, $"/user-management-service/central/protected/api/v1/tenants/{tenantId}/status"),
            (HttpMethod.Get, "/user-management-service/central/public/api/v1/tenants/lookup?company=Anything"),
        ];

        foreach ((HttpMethod method, string url) in removedEndpoints)
        {
            HttpResponseMessage response = await Client.SendAsTenantAsync(method, url, null, tenantId);
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound, $"{method} {url}");
        }
    }

    [Fact]
    public async Task TokenWithoutValidTenantIdClaim_IsForbidden()
    {
        // No token at all -> 401.
        HttpResponseMessage anonymous = await Client.GetAsync(new Uri(UsersBaseUrl, UriKind.Relative));
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // A signed tenant_admin token without a tenant_id claim -> 403.
        HttpResponseMessage noClaimList = await Client.SendWithRolesAsync(HttpMethod.Get, UsersBaseUrl, null, TenantAdminRole);
        await ShouldBeProblemAsync(noClaimList, HttpStatusCode.Forbidden, "forbidden");

        HttpResponseMessage noClaimInvite = await Client.SendWithRolesAsync(
            HttpMethod.Post,
            UsersBaseUrl,
            new { email = "someone@nowhere.com", fullName = "Someone", role = MemberRole },
            TenantAdminRole);
        await ShouldBeProblemAsync(noClaimInvite, HttpStatusCode.Forbidden, "forbidden");

        // An empty tenant id, or one that belongs to no company, is refused the same way.
        HttpResponseMessage emptyTenant = await Client.SendAsTenantAsync(HttpMethod.Get, $"{UsersBaseUrl}/me", null, Guid.Empty);
        await ShouldBeProblemAsync(emptyTenant, HttpStatusCode.Forbidden, "forbidden");

        HttpResponseMessage unknownTenant = await Client.SendAsTenantAsync(HttpMethod.Get, UsersBaseUrl, null, Guid.NewGuid());
        await ShouldBeProblemAsync(unknownTenant, HttpStatusCode.Forbidden, "forbidden");

        // A tenant id in the query string cannot stand in for the missing claim, even for a real company.
        Guid realTenantId = await CreateTenantAsync();
        HttpResponseMessage queryTenant = await Client.SendWithRolesAsync(
            HttpMethod.Get, $"{UsersBaseUrl}?tenantId={realTenantId}&tenant_id={realTenantId}", null, TenantAdminRole);
        await ShouldBeProblemAsync(queryTenant, HttpStatusCode.Forbidden, "forbidden");
    }

    [Fact]
    public async Task PasswordResetToken_IsRejectedByEveryUsersEndpoint()
    {
        const string company = "Epsilon Ltd";
        const string owner = "owner@epsilon.com";

        await RegisterCompanyPublicAsync(company, owner);
        string otp = Factory.EmailSender.ExtractOtpFor(owner);

        HttpResponseMessage otpLoginResponse = await LoginAsync(company, owner, otp);
        otpLoginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        LoginResponseDto otpLogin = await ReadAsync<LoginResponseDto>(otpLoginResponse);
        otpLogin.RequiresPasswordChange.ShouldBeTrue();
        ClaimValue(otpLogin.AccessToken, "token_use").ShouldBe("password_reset");
        ClaimValue(otpLogin.AccessToken, "tenant_id").ShouldNotBeNullOrWhiteSpace();

        string self = $"{UsersBaseUrl}/{otpLogin.UserId}";
        (HttpMethod Method, string Url, object? Body)[] usersEndpoints =
        [
            (HttpMethod.Get, UsersBaseUrl, null),
            (HttpMethod.Get, $"{UsersBaseUrl}/me", null),
            (HttpMethod.Get, self, null),
            (HttpMethod.Post, UsersBaseUrl, new { email = "blocked@epsilon.com", fullName = "Blocked", role = MemberRole }),
            (HttpMethod.Patch, self, new { fullName = "Renamed" }),
            (HttpMethod.Delete, self, null),
            (HttpMethod.Post, $"{self}/resend-otp", null),
        ];

        foreach ((HttpMethod method, string url, object? body) in usersEndpoints)
        {
            HttpResponseMessage response = await Client.SendWithBearerAsync(method, url, body, otpLogin.AccessToken);
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden, $"{method} {url}");
        }

        // Once the password is set, a normal access token works.
        LoginResponseDto login = await ActivateAndLoginAsync(company, owner, "EpsilonPass@2026");
        HttpResponseMessage me = await Client.SendWithBearerAsync(HttpMethod.Get, $"{UsersBaseUrl}/me", null, login.AccessToken);
        me.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UserCrudAndResendOtp_WorksEndToEnd()
    {
        const string company = "Delta Labs";
        const string owner = "owner@deltalabs.com";
        const string developer = "dev@deltalabs.com";

        await RegisterCompanyPublicAsync(company, owner);
        LoginResponseDto login = await ActivateAndLoginAsync(company, owner, "DeltaAdmin@2026");
        Guid tenantId = await GetTenantIdAsync(company);

        // Register user.
        UserDto created = await InviteUserAsync(login.AccessToken, developer, "Dev User");
        created.Role.ShouldBe(UserRole.Member);

        // Duplicate email (case-insensitive) returns 409 Conflict.
        HttpResponseMessage duplicate = await Client.SendWithBearerAsync(
            HttpMethod.Post,
            UsersBaseUrl,
            new { email = "DEV@deltalabs.com", fullName = "Duplicate", role = MemberRole },
            login.AccessToken);
        await ShouldBeProblemAsync(duplicate, HttpStatusCode.Conflict, "conflict");

        // Get by id.
        HttpResponseMessage getResponse = await Client.SendWithBearerAsync(
            HttpMethod.Get, $"{UsersBaseUrl}/{created.Id}", null, login.AccessToken);
        getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync<UserDto>(getResponse)).Email.ShouldBe(developer);

        // Update user.
        HttpResponseMessage patchResponse = await Client.SendWithBearerAsync(
            HttpMethod.Patch,
            $"{UsersBaseUrl}/{created.Id}",
            new { fullName = "Senior Dev User", role = "Admin", isActive = true },
            login.AccessToken);
        patchResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        UserDto updated = await ReadAsync<UserDto>(patchResponse);
        updated.FullName.ShouldBe("Senior Dev User");
        updated.Role.ShouldBe(UserRole.Admin);
        updated.IsActive.ShouldBeTrue();

        // Resend OTP: a new OTP is emailed (company name, no tenant id) and the old one stops working.
        string firstOtp = Factory.EmailSender.ExtractOtpFor(developer);
        HttpResponseMessage resendResponse = await Client.SendWithBearerAsync(
            HttpMethod.Post, $"{UsersBaseUrl}/{created.Id}/resend-otp", null, login.AccessToken);
        resendResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync<UserDto>(resendResponse)).MustChangePassword.ShouldBeTrue();

        string secondOtp = Factory.EmailSender.ExtractOtpFor(developer);
        secondOtp.ShouldNotBe(firstOtp);
        ShouldNameCompanyButNotTenantId(Factory.EmailSender.FindLastFor(developer).ShouldNotBeNull(), company, tenantId);

        HttpResponseMessage staleOtp = await LoginAsync(company, developer, firstOtp);
        await ShouldBeProblemAsync(staleOtp, HttpStatusCode.Unauthorized, "unauthorized", InvalidOneTimePasswordMessage);

        HttpResponseMessage freshOtp = await LoginAsync(company, developer, secondOtp);
        freshOtp.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync<LoginResponseDto>(freshOtp)).RequiresPasswordChange.ShouldBeTrue();

        // List users with search + role + active filters.
        PaginatedResponseDto<UserDto> filtered = await ListUsersAsync(
            login.AccessToken, "?search=senior&role=Admin&isActive=true&pageNumber=1&pageSize=10");
        filtered.Items.Select(u => u.Id).ShouldBe([created.Id], ignoreOrder: true);

        // Self-delete is blocked (400); deleting another user soft-deletes it (204 -> 404).
        HttpResponseMessage selfDelete = await Client.SendWithBearerAsync(
            HttpMethod.Delete, $"{UsersBaseUrl}/{login.UserId}", null, login.AccessToken);
        await ShouldBeProblemAsync(selfDelete, HttpStatusCode.BadRequest, "bad_request");

        HttpResponseMessage deleteResponse = await Client.SendWithBearerAsync(
            HttpMethod.Delete, $"{UsersBaseUrl}/{created.Id}", null, login.AccessToken);
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        HttpResponseMessage getDeleted = await Client.SendWithBearerAsync(
            HttpMethod.Get, $"{UsersBaseUrl}/{created.Id}", null, login.AccessToken);
        await ShouldBeProblemAsync(getDeleted, HttpStatusCode.NotFound, "not_found");

        PaginatedResponseDto<UserDto> remaining = await ListUsersAsync(login.AccessToken);
        remaining.Items.Select(u => u.Id).ShouldBe([login.UserId], ignoreOrder: true);
    }

    [Fact]
    public async Task RegisterCompany_DuplicateCompanyOrDatabaseName_ReturnsConflict()
    {
        await RegisterCompanyPublicAsync("Unique Co", "first@uniqueco.com");

        HttpResponseMessage duplicateName = await Client.PostAsJsonAsync(
            PublicCompanyRegisterUrl,
            new { companyName = "unique co", companyEmail = "second@uniqueco.com" });
        await ShouldBeProblemAsync(duplicateName, HttpStatusCode.Conflict, "conflict");

        HttpResponseMessage duplicateDatabaseName = await Client.PostAsJsonAsync(
            PublicCompanyRegisterUrl,
            new { companyName = "Unique-Co", companyEmail = "third@uniqueco.com" });
        await ShouldBeProblemAsync(duplicateDatabaseName, HttpStatusCode.Conflict, "conflict");
    }

    private async Task<RegisterCompanyResponseDto> RegisterCompanyPublicAsync(
        string companyName,
        string companyEmail,
        string? adminFullName = null)
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            PublicCompanyRegisterUrl,
            new { companyName, companyEmail, adminFullName });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return await ReadAsync<RegisterCompanyResponseDto>(response);
    }

    private Task<HttpResponseMessage> LoginAsync(string companyName, string email, string password) =>
        Client.PostAsJsonAsync(LoginUrl, new { companyName, email, password });

    private Task<HttpResponseMessage> ChangePasswordAsync(
        string companyName,
        string email,
        string currentPassword,
        string newPassword) =>
        Client.PostAsJsonAsync(ChangePasswordUrl, new { companyName, email, currentPassword, newPassword });

    // Uses the OTP from the user's latest email to set a permanent password, then signs in with it.
    private async Task<LoginResponseDto> ActivateAndLoginAsync(string companyName, string email, string password)
    {
        string otp = Factory.EmailSender.ExtractOtpFor(email);

        HttpResponseMessage changePassword = await ChangePasswordAsync(companyName, email, otp, password);
        changePassword.StatusCode.ShouldBe(HttpStatusCode.OK);

        HttpResponseMessage response = await LoginAsync(companyName, email, password);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        LoginResponseDto login = await ReadAsync<LoginResponseDto>(response);
        login.RequiresPasswordChange.ShouldBeFalse();
        return login;
    }

    private async Task<UserDto> InviteUserAsync(string adminToken, string email, string fullName, string role = MemberRole)
    {
        HttpResponseMessage response = await Client.SendWithBearerAsync(
            HttpMethod.Post, UsersBaseUrl, new { email, fullName, role }, adminToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return await ReadAsync<UserDto>(response);
    }

    private async Task<PaginatedResponseDto<UserDto>> ListUsersAsync(string token, string query = "")
    {
        HttpResponseMessage response = await Client.SendWithBearerAsync(HttpMethod.Get, UsersBaseUrl + query, null, token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await ReadAsync<PaginatedResponseDto<UserDto>>(response);
    }

    // Puts the given tenant id everywhere an old client could send one (query string and headers).
    // The API must ignore all of them.
    private async Task<HttpResponseMessage> SendWithSpoofedTenantAsync(
        HttpMethod method,
        string url,
        object? body,
        string? token,
        Guid spoofedTenantId)
    {
        using var request = new HttpRequestMessage(
            method,
            new Uri($"{url}?tenantId={spoofedTenantId}&tenant_id={spoofedTenantId}", UriKind.Relative));

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        request.Headers.Add("X-Tenant-Id", spoofedTenantId.ToString());
        request.Headers.Add("X-Sub-Tenant-Id", spoofedTenantId.ToString());

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Client.SendAsync(request);
    }

    private async Task<Guid> GetTenantIdAsync(string companyName)
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        CentralDbContext centralDb = scope.ServiceProvider.GetRequiredService<CentralDbContext>();

        TenantEntity tenant = await centralDb.Tenants.AsNoTracking().SingleAsync(t => t.DisplayName == companyName);
        return tenant.TenantId;
    }

    private async Task SetTenantStatusAsync(string companyName, TenantStatus status)
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        CentralDbContext centralDb = scope.ServiceProvider.GetRequiredService<CentralDbContext>();

        TenantEntity tenant = await centralDb.Tenants.SingleAsync(t => t.DisplayName == companyName);
        tenant.Status = status;
        await centralDb.SaveChangesAsync();
    }

    private static void ShouldNameCompanyButNotTenantId(EmailMessage email, string companyName, Guid tenantId)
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

    private static string? ClaimValue(string accessToken, string claimType) =>
        new JwtSecurityTokenHandler().ReadJwtToken(accessToken).Claims.FirstOrDefault(c => c.Type == claimType)?.Value;

    private static Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<JsonElement>(JsonTestOptions.Default);

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
        where T : class
    {
        T? value = await response.Content.ReadFromJsonAsync<T>(JsonTestOptions.Default);
        return value.ShouldNotBeNull();
    }

    private static T As<T>(JsonElement json)
        where T : class =>
        json.Deserialize<T>(JsonTestOptions.Default).ShouldNotBeNull();

    private static IEnumerable<string> PropertyNames(JsonElement json) =>
        json.EnumerateObject().Select(p => p.Name);

    private static async Task ShouldBeProblemAsync(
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

    private static async Task ShouldHaveValidationErrorAsync(HttpResponseMessage response, string propertyName, string message)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        JsonElement problem = await ReadJsonAsync(response);
        problem.GetProperty("errorCode").GetString().ShouldBe("validation_error");
        problem.GetProperty("errors").TryGetProperty(propertyName, out JsonElement messages)
            .ShouldBeTrue($"errors should contain '{propertyName}'");
        messages.EnumerateArray().Select(m => m.GetString()).ShouldContain(message);
    }

    private static async Task<bool> DatabaseExistsInPostgresAsync(string databaseName)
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
}
