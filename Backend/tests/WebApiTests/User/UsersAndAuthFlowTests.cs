// =============================================================================
// FILE    : UsersAndAuthFlowTests.cs
// LAYER   : tests -> WebApiTests -> User   (end-to-end API tests with PostgreSQL)
// PURPOSE : Verifies the company + user management flow. Clients never send or
//           receive a tenant id:
//             - Public company registration -> creates <CompanyName>Db and
//               emails an OTP that names the company (never the tenant id)
//             - Sign-in is email + password; an optional company name picks
//               the workspace (trimmed, case-insensitive). Unknown email, wrong
//               password and an unusable company fail with the same 401
//             - Protected endpoints take the tenant ONLY from the JWT
//               `tenant_id` claim; ?tenantId= / X-Tenant-Id are ignored
//             - Tokens without a valid tenant_id claim and password-reset
//               tokens are refused (403)
//             - User CRUD, resend OTP and permission checks (Administrator vs
//               Member)
//           Multi-company accounts, per-company roles and product
//           subscriptions are covered by Access/MultiTenantAccessTests.
// =============================================================================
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
using Domain.Common.Access;
using Shouldly;
using WebApiTests.Fixtures;
using WebApiTests.Helpers;
using WebApiTests.Infrastructure;

namespace WebApiTests.User;

public sealed class UsersAndAuthFlowTests(TestWebApplicationFactory factory) : ApiFlowTestBase(factory)
{
    private const string AlphaCompany = "Alpha Solutions";
    private const string AlphaAdmin = "admin@alpha.com";
    private const string AlphaPassword = "AlphaPass@2026";
    private const string BetaCompany = "Beta Holdings";
    private const string BetaAdmin = "admin@beta.com";
    private const string BetaPassword = "BetaPass@2026";

    private static readonly string[] RegisterCompanyResponseProperties = ["companyName", "adminEmail", "products", "message"];

    private static readonly string[] LoginResponseProperties =
    [
        "accessToken", "expiresAt", "requiresPasswordChange", "requiresWorkspaceSelection", "userId", "companyName",
        "email", "fullName", "workspaces", "roles", "products", "permissions", "message",
    ];

    private static readonly string[] ChangePasswordResponseProperties = ["email", "message"];

    [Fact]
    public async Task FullCompanyAndUserOnboardingFlow_NeverExposesTenantId()
    {
        const string company = "Bereket Tech";
        const string owner = "owner@berekettech.com";
        const string member = "user1@berekettech.com";
        const string secondAdmin = "user2@berekettech.com";

        // 1. Public company registration (no auth): 201 without any tenant id.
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
        registered.Products.ShouldBeEmpty();

        // PostgreSQL actually created BereketTechDb; the tenant id stays on the server.
        (await DatabaseExistsInPostgresAsync("BereketTechDb")).ShouldBeTrue();
        Guid tenantId = await GetTenantIdAsync(company);

        // 2. The OTP email names the company but never the tenant id.
        EmailMessage adminEmail = Factory.EmailSender.FindLastFor(owner).ShouldNotBeNull();
        ShouldNameCompanyButNotTenantId(adminEmail, company, tenantId);
        string adminOtp = Factory.EmailSender.ExtractOtpFor(owner);

        // 3. Signing in with the OTP returns requiresPasswordChange and a restricted token
        //    that belongs to no company.
        HttpResponseMessage otpLoginResponse = await LoginAsync(owner, adminOtp);
        otpLoginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonElement otpLoginJson = await ReadJsonAsync(otpLoginResponse);
        PropertyNames(otpLoginJson).ShouldBe(LoginResponseProperties, ignoreOrder: true);
        LoginResponseDto otpLogin = As<LoginResponseDto>(otpLoginJson);
        otpLogin.RequiresPasswordChange.ShouldBeTrue();
        otpLogin.CompanyName.ShouldBeNull();
        ClaimValue(otpLogin.AccessToken, "token_use").ShouldBe("password_reset");
        ClaimValue(otpLogin.AccessToken, "tenant_id").ShouldBeNull();

        HttpResponseMessage blockedCreate = await Client.SendWithBearerAsync(
            HttpMethod.Post, UsersBaseUrl, new { email = "blocked@berekettech.com", fullName = "Blocked" }, otpLogin.AccessToken);
        blockedCreate.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 4. The admin chooses a permanent password with the OTP.
        const string adminPassword = "AdminPassword@2026";
        HttpResponseMessage changePasswordResponse = await ChangePasswordAsync(owner, adminOtp, adminPassword);
        changePasswordResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonElement changePasswordJson = await ReadJsonAsync(changePasswordResponse);
        PropertyNames(changePasswordJson).ShouldBe(ChangePasswordResponseProperties, ignoreOrder: true);
        As<ChangePasswordResponseDto>(changePasswordJson).Email.ShouldBe(owner);

        // The OTP is single use.
        HttpResponseMessage reusedOtp = await LoginAsync(owner, adminOtp);
        await ShouldBeProblemAsync(reusedOtp, HttpStatusCode.Unauthorized, "unauthorized", InvalidCredentialsMessage);

        // 5. One company -> signed straight in; the tenant id travels only inside the token.
        LoginResponseDto adminLogin = await LoginOkAsync(owner, adminPassword);
        adminLogin.RequiresWorkspaceSelection.ShouldBeFalse();
        adminLogin.CompanyName.ShouldBe(company);
        adminLogin.Email.ShouldBe(owner);
        adminLogin.FullName.ShouldBe("Bereket Afework");
        adminLogin.Workspaces.Select(w => w.CompanyName).ShouldBe([company]);
        adminLogin.Roles.Select(r => r.Name).ShouldBe(["Administrator"]);
        adminLogin.Products.ShouldBeEmpty();
        adminLogin.Permissions.ShouldContain(Permissions.Platform.UsersManage);
        ClaimValue(adminLogin.AccessToken, "tenant_id").ShouldBe(tenantId.ToString());
        ClaimValue(adminLogin.AccessToken, "token_use").ShouldBe("access");
        ClaimValues(adminLogin.AccessToken, "permissions").ShouldBe(adminLogin.Permissions, ignoreOrder: true);

        // 6. The admin invites people - no tenant id anywhere in the request or the response.
        HttpResponseMessage inviteResponse = await Client.SendWithBearerAsync(
            HttpMethod.Post, UsersBaseUrl, new { email = member, fullName = "User One" }, adminLogin.AccessToken);
        inviteResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        JsonElement invitedJson = await ReadJsonAsync(inviteResponse);
        invitedJson.TryGetProperty("tenantId", out _).ShouldBeFalse();
        UserDto user1 = As<UserDto>(invitedJson);
        user1.Email.ShouldBe(member);
        user1.Roles.Select(r => r.Name).ShouldBe(["Member"]);
        user1.MustChangePassword.ShouldBeTrue();
        inviteResponse.Headers.Location.ShouldNotBeNull().ToString().ShouldEndWith($"/users/{user1.Id}");

        UserDto user2 = await InviteUserAsync(adminLogin.AccessToken, secondAdmin, "User Two", AdministratorRoleId);
        user2.Roles.Select(r => r.Id).ShouldBe([AdministratorRoleId]);

        // 7. The invitation email names the company, not the tenant id.
        ShouldNameCompanyButNotTenantId(Factory.EmailSender.FindLastFor(member).ShouldNotBeNull(), company, tenantId);

        // 8. The invited member chooses a password and signs in.
        LoginResponseDto memberLogin = await ActivateAndLoginAsync(member, "MemberPassword@2026");
        memberLogin.UserId.ShouldBe(user1.Id);
        memberLogin.Roles.Select(r => r.Name).ShouldBe(["Member"]);
        memberLogin.Permissions.ShouldBe([Permissions.Platform.UsersRead]);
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

        // ...but has no platform.users.manage permission (403).
        (HttpMethod Method, string Url, object? Body)[] manageEndpoints =
        [
            (HttpMethod.Post, UsersBaseUrl, new { email = "nope@berekettech.com", fullName = "No" }),
            (HttpMethod.Patch, $"{UsersBaseUrl}/{user2.Id}", new { isActive = false }),
            (HttpMethod.Delete, $"{UsersBaseUrl}/{user2.Id}", null),
            (HttpMethod.Post, $"{UsersBaseUrl}/{user2.Id}/resend-otp", null),
        ];

        foreach ((HttpMethod method, string url, object? body) in manageEndpoints)
        {
            HttpResponseMessage response = await Client.SendWithBearerAsync(method, url, body, memberLogin.AccessToken);
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden, $"{method} {url}");
        }

        // 10. The admin lists the same three users; no user carries a tenant id.
        HttpResponseMessage adminListResponse = await Client.SendWithBearerAsync(
            HttpMethod.Get, UsersBaseUrl, null, adminLogin.AccessToken);
        JsonElement adminListJson = await ReadJsonAsync(adminListResponse);
        adminListJson.GetProperty("items").EnumerateArray()
            .Select(u => u.TryGetProperty("tenantId", out _))
            .ShouldAllBe(hasTenantId => !hasTenantId);
        As<PaginatedResponseDto<UserDto>>(adminListJson).Items.Select(u => u.Id)
            .ShouldBe([adminLogin.UserId, user1.Id, user2.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task CompanyName_IsCaseInsensitiveAndTrimmed_AtLogin()
    {
        await RegisterCompanyAsync(AlphaCompany, AlphaAdmin);
        await ActivateAccountAsync(AlphaAdmin, AlphaPassword);

        string[] spellings = [AlphaCompany, "ALPHA SOLUTIONS", "  aLpHa SoLuTiOnS  "];
        foreach (string spelling in spellings)
        {
            // The response always carries the registered spelling of the company name.
            LoginResponseDto login = await LoginOkAsync(AlphaAdmin, AlphaPassword, spelling);
            login.CompanyName.ShouldBe(AlphaCompany, $"company name '{spelling}'");
        }
    }

    [Fact]
    public async Task UnknownEmailWrongPasswordOrForeignCompany_AllFailWithTheSameGenericUnauthorized()
    {
        const string company = "Gamma Corp";
        const string admin = "owner@gamma.com";
        const string password = "GammaPass@2026";

        await RegisterCompanyAsync(company, admin);
        await ActivateAccountAsync(admin, password);
        await RegisterCompanyAsync("Other Co", "owner@otherco.com");

        (string Scenario, HttpResponseMessage Response)[] failures =
        [
            ("login: unknown email", await LoginAsync("nobody@gamma.com", password)),
            ("login: wrong password", await LoginAsync(admin, "WrongPassword@2026")),
            ("login: unknown company", await LoginAsync(admin, password, "No Such Company")),
            ("login: a company the account does not belong to", await LoginAsync(admin, password, "Other Co")),
            ("change-password: unknown email", await ChangePasswordAsync("nobody@gamma.com", password, "NewGammaPass@2026")),
            ("change-password: wrong password", await ChangePasswordAsync(admin, "WrongPassword@2026", "NewGammaPass@2026")),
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
    public async Task BlankEmail_ReturnsValidationProblem(string email)
    {
        HttpResponseMessage login = await LoginAsync(email, "Whatever@2026");
        await ShouldHaveValidationErrorAsync(login, "Email", "Email is required.");

        HttpResponseMessage changePassword = await ChangePasswordAsync(email, "Whatever@2026", "NewPassword@2026");
        await ShouldHaveValidationErrorAsync(changePassword, "Email", "Email is required.");

        // Leaving email out of the body altogether is rejected by JSON model binding (`required`).
        HttpResponseMessage withoutEmail = await Client.PostAsJsonAsync(LoginUrl, new { password = "Whatever@2026" });
        withoutEmail.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task InactiveCompany_CannotBeEntered_AndItsExistingTokensAreRefused()
    {
        const string company = "Dormant Co";
        const string admin = "owner@dormant.com";
        const string password = "DormantPass@2026";

        await RegisterCompanyAsync(company, admin);
        LoginResponseDto login = await ActivateAndLoginAsync(admin, password);

        TenantStatus[] inactiveStatuses = [TenantStatus.Pending, TenantStatus.Suspended, TenantStatus.Deactivated];
        foreach (TenantStatus status in inactiveStatuses)
        {
            await SetTenantStatusAsync(company, status);

            // Naming the company fails like an unknown company, so sign-in reveals nothing.
            HttpResponseMessage named = await LoginAsync(admin, password, company);
            await ShouldBeProblemAsync(
                named, HttpStatusCode.Unauthorized, "unauthorized", InvalidCredentialsMessage, $"login while {status}");

            // Without a company name the account simply has no active workspace left.
            HttpResponseMessage unnamed = await LoginAsync(admin, password);
            await ShouldBeProblemAsync(unnamed, HttpStatusCode.Forbidden, "forbidden", because: $"login while {status}");

            HttpResponseMessage list = await Client.SendWithBearerAsync(HttpMethod.Get, UsersBaseUrl, null, login.AccessToken);
            await ShouldBeProblemAsync(list, HttpStatusCode.Forbidden, "forbidden", because: $"token while {status}");
        }

        await SetTenantStatusAsync(company, TenantStatus.Active);

        (await LoginAsync(admin, password, company)).StatusCode.ShouldBe(HttpStatusCode.OK);
        HttpResponseMessage reactivated = await Client.SendWithBearerAsync(HttpMethod.Get, UsersBaseUrl, null, login.AccessToken);
        reactivated.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CompanyToken_OnlyReachesItsOwnUsers_EvenWhenAnotherTenantIdIsSent()
    {
        const string betaStaffEmail = "staff@beta.com";
        const string intruderEmail = "intruder@beta.com";

        await RegisterCompanyAsync(AlphaCompany, AlphaAdmin);
        await RegisterCompanyAsync(BetaCompany, BetaAdmin);
        LoginResponseDto alpha = await ActivateAndLoginAsync(AlphaAdmin, AlphaPassword);
        LoginResponseDto beta = await ActivateAndLoginAsync(BetaAdmin, BetaPassword);
        UserDto betaStaff = await InviteUserAsync(beta.AccessToken, betaStaffEmail, "Beta Staff");

        Guid alphaTenantId = await GetTenantIdAsync(AlphaCompany);
        Guid betaTenantId = await GetTenantIdAsync(BetaCompany);

        // Listing with Beta's id in ?tenantId=, ?tenant_id=, X-Tenant-Id and X-Sub-Tenant-Id still lists Alpha only.
        HttpResponseMessage spoofedList = await SendWithSpoofedTenantAsync(
            HttpMethod.Get, UsersBaseUrl, null, alpha.AccessToken, betaTenantId);
        spoofedList.StatusCode.ShouldBe(HttpStatusCode.OK);
        PaginatedResponseDto<UserDto> alphaView = await ReadAsync<PaginatedResponseDto<UserDto>>(spoofedList);
        alphaView.Items.Select(u => u.Email).ShouldBe([AlphaAdmin]);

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

        // A user created while "pointing" at Beta lands in Alpha's company.
        HttpResponseMessage spoofedCreate = await SendWithSpoofedTenantAsync(
            HttpMethod.Post, UsersBaseUrl, new { email = intruderEmail, fullName = "Intruder" }, alpha.AccessToken, betaTenantId);
        spoofedCreate.StatusCode.ShouldBe(HttpStatusCode.Created);

        (await ListUsersAsync(alpha.AccessToken)).Items.Select(u => u.Email)
            .ShouldBe([AlphaAdmin, intruderEmail], ignoreOrder: true);
        (await ListUsersAsync(beta.AccessToken)).Items.Select(u => u.Email)
            .ShouldBe([BetaAdmin, betaStaffEmail], ignoreOrder: true);

        UserDto betaStaffAfter = await ReadAsync<UserDto>(await Client.SendWithBearerAsync(
            HttpMethod.Get, $"{UsersBaseUrl}/{betaStaff.Id}", null, beta.AccessToken));
        betaStaffAfter.FullName.ShouldBe("Beta Staff");
        betaStaffAfter.IsActive.ShouldBeTrue();

        // Sign-in ignores tenant ids too.
        HttpResponseMessage spoofedLogin = await SendWithSpoofedTenantAsync(
            HttpMethod.Post, LoginUrl, new { email = AlphaAdmin, password = AlphaPassword }, token: null, betaTenantId);
        spoofedLogin.StatusCode.ShouldBe(HttpStatusCode.OK);
        LoginResponseDto alphaLogin = await ReadAsync<LoginResponseDto>(spoofedLogin);
        alphaLogin.CompanyName.ShouldBe(AlphaCompany);
        ClaimValue(alphaLogin.AccessToken, "tenant_id").ShouldBe(alphaTenantId.ToString());

        // Alpha's admin cannot switch into Beta: they are not a member there.
        HttpResponseMessage crossSwitch = await SelectWorkspaceAsync(alpha.AccessToken, BetaCompany);
        await ShouldBeProblemAsync(crossSwitch, HttpStatusCode.Forbidden, "forbidden");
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

        // A signed access token without a tenant_id claim -> 403.
        HttpResponseMessage noClaimList = await Client.SendWithRolesAsync(HttpMethod.Get, UsersBaseUrl, null);
        await ShouldBeProblemAsync(noClaimList, HttpStatusCode.Forbidden, "forbidden");

        HttpResponseMessage noClaimInvite = await Client.SendWithRolesAsync(
            HttpMethod.Post, UsersBaseUrl, new { email = "someone@nowhere.com", fullName = "Someone" });
        await ShouldBeProblemAsync(noClaimInvite, HttpStatusCode.Forbidden, "forbidden");

        // An empty tenant id, or one that belongs to no company, is refused the same way.
        HttpResponseMessage emptyTenant = await Client.SendAsTenantAsync(HttpMethod.Get, $"{UsersBaseUrl}/me", null, Guid.Empty);
        await ShouldBeProblemAsync(emptyTenant, HttpStatusCode.Forbidden, "forbidden");

        HttpResponseMessage unknownTenant = await Client.SendAsTenantAsync(HttpMethod.Get, UsersBaseUrl, null, Guid.NewGuid());
        await ShouldBeProblemAsync(unknownTenant, HttpStatusCode.Forbidden, "forbidden");

        // A tenant id in the query string cannot stand in for the missing claim, even for a real company.
        Guid realTenantId = await CreateTenantAsync();
        HttpResponseMessage queryTenant = await Client.SendWithRolesAsync(
            HttpMethod.Get, $"{UsersBaseUrl}?tenantId={realTenantId}&tenant_id={realTenantId}", null);
        await ShouldBeProblemAsync(queryTenant, HttpStatusCode.Forbidden, "forbidden");
    }

    [Fact]
    public async Task PasswordResetToken_IsRejectedByEveryProtectedEndpoint()
    {
        const string owner = "owner@epsilon.com";

        await RegisterCompanyAsync("Epsilon Ltd", owner);
        string otp = Factory.EmailSender.ExtractOtpFor(owner);

        LoginResponseDto otpLogin = await LoginOkAsync(owner, otp);
        otpLogin.RequiresPasswordChange.ShouldBeTrue();
        ClaimValue(otpLogin.AccessToken, "token_use").ShouldBe("password_reset");

        string self = $"{UsersBaseUrl}/{otpLogin.UserId}";
        (HttpMethod Method, string Url, object? Body)[] endpoints =
        [
            (HttpMethod.Get, UsersBaseUrl, null),
            (HttpMethod.Get, $"{UsersBaseUrl}/me", null),
            (HttpMethod.Get, self, null),
            (HttpMethod.Post, UsersBaseUrl, new { email = "blocked@epsilon.com", fullName = "Blocked" }),
            (HttpMethod.Patch, self, new { fullName = "Renamed" }),
            (HttpMethod.Delete, self, null),
            (HttpMethod.Post, $"{self}/resend-otp", null),
            (HttpMethod.Get, RolesUrl, null),
            (HttpMethod.Get, AccessMeUrl, null),
            (HttpMethod.Get, WorkspacesUrl, null),
            (HttpMethod.Post, SelectWorkspaceUrl, new { companyName = "Epsilon Ltd" }),
        ];

        foreach ((HttpMethod method, string url, object? body) in endpoints)
        {
            HttpResponseMessage response = await Client.SendWithBearerAsync(method, url, body, otpLogin.AccessToken);
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden, $"{method} {url}");
        }

        // Once the password is set, a normal access token works.
        LoginResponseDto login = await ActivateAndLoginAsync(owner, "EpsilonPass@2026");
        HttpResponseMessage me = await Client.SendWithBearerAsync(HttpMethod.Get, $"{UsersBaseUrl}/me", null, login.AccessToken);
        me.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UserCrudAndResendOtp_WorksEndToEnd()
    {
        const string company = "Delta Labs";
        const string owner = "owner@deltalabs.com";
        const string developer = "dev@deltalabs.com";

        await RegisterCompanyAsync(company, owner);
        LoginResponseDto login = await ActivateAndLoginAsync(owner, "DeltaAdmin@2026");
        Guid tenantId = await GetTenantIdAsync(company);

        UserDto created = await InviteUserAsync(login.AccessToken, developer, "Dev User");
        created.Roles.Select(r => r.Id).ShouldBe([MemberRoleId]);

        // Duplicate email (case-insensitive) returns 409 Conflict.
        HttpResponseMessage duplicate = await Client.SendWithBearerAsync(
            HttpMethod.Post, UsersBaseUrl, new { email = "DEV@deltalabs.com", fullName = "Duplicate" }, login.AccessToken);
        await ShouldBeProblemAsync(duplicate, HttpStatusCode.Conflict, "conflict");

        // An unknown role id is rejected.
        HttpResponseMessage unknownRole = await Client.SendWithBearerAsync(
            HttpMethod.Post, UsersBaseUrl, new { email = "x@deltalabs.com", fullName = "X", roleIds = new[] { Guid.NewGuid() } }, login.AccessToken);
        await ShouldBeProblemAsync(unknownRole, HttpStatusCode.BadRequest, "bad_request");

        // Get by id.
        HttpResponseMessage getResponse = await Client.SendWithBearerAsync(
            HttpMethod.Get, $"{UsersBaseUrl}/{created.Id}", null, login.AccessToken);
        (await ReadAsync<UserDto>(getResponse)).Email.ShouldBe(developer);

        // Update name, roles and active flag.
        HttpResponseMessage patchResponse = await Client.SendWithBearerAsync(
            HttpMethod.Patch,
            $"{UsersBaseUrl}/{created.Id}",
            new { fullName = "Senior Dev User", roleIds = new[] { AdministratorRoleId, MemberRoleId }, isActive = true },
            login.AccessToken);
        patchResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        UserDto updated = await ReadAsync<UserDto>(patchResponse);
        updated.FullName.ShouldBe("Senior Dev User");
        updated.Roles.Select(r => r.Name).ShouldBe(["Administrator", "Member"]);
        updated.IsActive.ShouldBeTrue();

        // Resend OTP while the account has no password: a new OTP is emailed and the old one stops working.
        string firstOtp = Factory.EmailSender.ExtractOtpFor(developer);
        HttpResponseMessage resendResponse = await Client.SendWithBearerAsync(
            HttpMethod.Post, $"{UsersBaseUrl}/{created.Id}/resend-otp", null, login.AccessToken);
        resendResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync<UserDto>(resendResponse)).MustChangePassword.ShouldBeTrue();

        string secondOtp = Factory.EmailSender.ExtractOtpFor(developer);
        secondOtp.ShouldNotBe(firstOtp);
        ShouldNameCompanyButNotTenantId(Factory.EmailSender.FindLastFor(developer).ShouldNotBeNull(), company, tenantId);

        HttpResponseMessage staleOtp = await LoginAsync(developer, firstOtp);
        await ShouldBeProblemAsync(staleOtp, HttpStatusCode.Unauthorized, "unauthorized", InvalidCredentialsMessage);
        (await LoginOkAsync(developer, secondOtp)).RequiresPasswordChange.ShouldBeTrue();

        // List users with search + role + active filters.
        PaginatedResponseDto<UserDto> filtered = await ListUsersAsync(
            login.AccessToken, $"?search=senior&roleId={AdministratorRoleId}&isActive=true&pageNumber=1&pageSize=10");
        filtered.Items.Select(u => u.Id).ShouldBe([created.Id]);

        // Self-delete is blocked (400); deleting another user removes them (204 -> 404).
        HttpResponseMessage selfDelete = await Client.SendWithBearerAsync(
            HttpMethod.Delete, $"{UsersBaseUrl}/{login.UserId}", null, login.AccessToken);
        await ShouldBeProblemAsync(selfDelete, HttpStatusCode.BadRequest, "bad_request");

        HttpResponseMessage deleteResponse = await Client.SendWithBearerAsync(
            HttpMethod.Delete, $"{UsersBaseUrl}/{created.Id}", null, login.AccessToken);
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        HttpResponseMessage getDeleted = await Client.SendWithBearerAsync(
            HttpMethod.Get, $"{UsersBaseUrl}/{created.Id}", null, login.AccessToken);
        await ShouldBeProblemAsync(getDeleted, HttpStatusCode.NotFound, "not_found");

        (await ListUsersAsync(login.AccessToken)).Items.Select(u => u.Id).ShouldBe([login.UserId]);

        // Inviting the removed person again restores them with the new roles.
        UserDto rejoined = await InviteUserAsync(login.AccessToken, developer, "Dev Again");
        rejoined.Id.ShouldBe(created.Id);
        rejoined.FullName.ShouldBe("Dev Again");
        rejoined.Roles.Select(r => r.Id).ShouldBe([MemberRoleId]);
    }

    [Fact]
    public async Task RegisterCompany_DuplicateCompanyOrDatabaseName_ReturnsConflict()
    {
        await RegisterCompanyAsync("Unique Co", "first@uniqueco.com");

        HttpResponseMessage duplicateName = await Client.PostAsJsonAsync(
            PublicCompanyRegisterUrl,
            new { companyName = "unique co", companyEmail = "second@uniqueco.com" });
        await ShouldBeProblemAsync(duplicateName, HttpStatusCode.Conflict, "conflict");

        HttpResponseMessage duplicateDatabaseName = await Client.PostAsJsonAsync(
            PublicCompanyRegisterUrl,
            new { companyName = "Unique-Co", companyEmail = "third@uniqueco.com" });
        await ShouldBeProblemAsync(duplicateDatabaseName, HttpStatusCode.Conflict, "conflict");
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
}
