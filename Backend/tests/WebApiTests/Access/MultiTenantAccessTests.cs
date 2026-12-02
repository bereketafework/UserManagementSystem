// =============================================================================
// FILE    : MultiTenantAccessTests.cs
// LAYER   : tests -> WebApiTests -> Access   (end-to-end API tests with PostgreSQL)
// PURPOSE : The three multi-tenant scenarios, end to end:
//             1. One email, many companies: ONE global account; sign in once,
//                pick a workspace, switch without the password again.
//             2. A different role in every company: roles live in each
//                company's database and never leak across companies.
//             3. Product subscriptions: a person only gets the permissions of
//                products their company subscribes to (company A: ERP + LMS +
//                EMR, company B: ERP only), and subscription changes apply on
//                the very next request.
//           Plus the safety rules around them (last Administrator, system
//           roles, platform-operator API key).
// =============================================================================
using System.Net;
using Application.Central.External.Tenant.RegisterCompany;
using Application.Central.Subscription;
using Application.MultiTenants.Access;
using Application.MultiTenants.Auth.Login;
using Application.MultiTenants.Role;
using Application.MultiTenants.User;
using Domain.Common.Access;
using Shouldly;
using WebApiTests.Fixtures;
using WebApiTests.Helpers;
using WebApiTests.Infrastructure;

namespace WebApiTests.Access;

public sealed class MultiTenantAccessTests(TestWebApplicationFactory factory) : ApiFlowTestBase(factory)
{
    private const string Alpha = "Alpha Group";
    private const string Beta = "Beta Clinic";
    private const string Owner = "owner@example.com";
    private const string OwnerPassword = "OwnerPass@2026";

    [Fact]
    public async Task SameEmail_RegistersSeveralCompanies_AsOneAccount_AndSwitchesWithoutPassword()
    {
        // The first company creates the account and emails a one-time password.
        await RegisterCompanyAsync(Alpha, Owner, "Olivia Owner", ProductCodes.Erp, ProductCodes.Lms, ProductCodes.Emr);
        await ActivateAccountAsync(Owner, OwnerPassword);

        // The same email registers a second company: same response shape, but the email
        // only says "sign in with your existing password" - the account is reused.
        RegisterCompanyResponseDto beta = await RegisterCompanyAsync(Beta, Owner, adminFullName: null, ProductCodes.Erp);
        beta.Products.ShouldBe([ProductCodes.Erp]);
        Factory.EmailSender.FindLastFor(Owner).ShouldNotBeNull().PlainTextBody.ShouldNotContain("One-Time Password");
        Should.Throw<InvalidOperationException>(() => Factory.EmailSender.ExtractOtpFor(Owner));
        (await CountAccountsAsync(Owner)).ShouldBe(1);

        // Signing in without a company asks the client to choose, with a token that only allows that.
        LoginResponseDto login = await LoginOkAsync(Owner, OwnerPassword);
        login.RequiresWorkspaceSelection.ShouldBeTrue();
        login.CompanyName.ShouldBeNull();
        login.Workspaces.Select(w => w.CompanyName).ShouldBe([Alpha, Beta]);
        ClaimValue(login.AccessToken, "token_use").ShouldBe("workspace_selection");
        ClaimValue(login.AccessToken, "tenant_id").ShouldBeNull();

        (await Client.SendWithBearerAsync(HttpMethod.Get, UsersBaseUrl, null, login.AccessToken))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        HttpResponseMessage workspaces = await Client.SendWithBearerAsync(HttpMethod.Get, WorkspacesUrl, null, login.AccessToken);
        (await ReadAsync<List<WorkspaceDto>>(workspaces)).Select(w => w.CompanyName).ShouldBe([Alpha, Beta]);

        // Choosing Alpha gives an Alpha token with Alpha's products.
        LoginResponseDto inAlpha = await SelectWorkspaceOkAsync(login.AccessToken, "alpha group");
        inAlpha.CompanyName.ShouldBe(Alpha);
        ClaimValue(inAlpha.AccessToken, "tenant_id").ShouldBe((await GetTenantIdAsync(Alpha)).ToString());
        ClaimValues(inAlpha.AccessToken, "products").ShouldBe([ProductCodes.Emr, ProductCodes.Erp, ProductCodes.Lms]);

        // Switching to Beta with the Alpha access token needs no password.
        LoginResponseDto inBeta = await SelectWorkspaceOkAsync(inAlpha.AccessToken, Beta);
        inBeta.CompanyName.ShouldBe(Beta);
        inBeta.UserId.ShouldBe(inAlpha.UserId);
        ClaimValue(inBeta.AccessToken, "tenant_id").ShouldBe((await GetTenantIdAsync(Beta)).ToString());
        ClaimValues(inBeta.AccessToken, "products").ShouldBe([ProductCodes.Erp]);

        // A company the account does not belong to (or that does not exist) cannot be selected.
        await RegisterCompanyAsync("Gamma Stores", "someone.else@example.com");
        await ShouldBeProblemAsync(await SelectWorkspaceAsync(inBeta.AccessToken, "Gamma Stores"), HttpStatusCode.Forbidden, "forbidden");
        await ShouldBeProblemAsync(await SelectWorkspaceAsync(inBeta.AccessToken, "Nowhere Ltd"), HttpStatusCode.Forbidden, "forbidden");

        // One password for every company: change it once, use it everywhere.
        (await ChangePasswordAsync(Owner, OwnerPassword, "NewOwnerPass@2026")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await LoginOkAsync(Owner, "NewOwnerPass@2026", Alpha)).CompanyName.ShouldBe(Alpha);
        (await LoginOkAsync(Owner, "NewOwnerPass@2026", Beta)).CompanyName.ShouldBe(Beta);
    }

    [Fact]
    public async Task SamePerson_HasIndependentRolesInEachCompany()
    {
        const string carol = "carol@example.com";
        const string carolPassword = "CarolPass@2026";

        await RegisterCompanyAsync(Alpha, "admin@alpha.com", null, ProductCodes.Erp, ProductCodes.Lms, ProductCodes.Emr);
        await RegisterCompanyAsync(Beta, "admin@beta.com", null, ProductCodes.Erp);
        LoginResponseDto alphaAdmin = await ActivateAndLoginAsync("admin@alpha.com", "AlphaAdmin@2026");
        LoginResponseDto betaAdmin = await ActivateAndLoginAsync("admin@beta.com", "BetaAdmin@2026");

        // Alpha invites Carol as a Member: new account, one-time password.
        await InviteUserAsync(alphaAdmin.AccessToken, carol, "Carol in Alpha");
        await ActivateAccountAsync(carol, carolPassword);

        // Beta invites the same Carol as an Accountant (ERP finance only): existing account,
        // no new password - and Beta cannot reset it.
        RoleDto accountant = await CreateRoleOkAsync(
            betaAdmin.AccessToken, "Accountant", Permissions.Erp.FinanceRead, Permissions.Erp.FinanceManage);
        UserDto carolInBeta = await InviteUserAsync(betaAdmin.AccessToken, carol, "Carol in Beta", accountant.Id);
        carolInBeta.MustChangePassword.ShouldBeFalse();
        Factory.EmailSender.FindLastFor(carol).ShouldNotBeNull().PlainTextBody.ShouldContain("existing password");

        HttpResponseMessage resetAttempt = await Client.SendWithBearerAsync(
            HttpMethod.Post, $"{UsersBaseUrl}/{carolInBeta.Id}/resend-otp", null, betaAdmin.AccessToken);
        await ShouldBeProblemAsync(resetAttempt, HttpStatusCode.BadRequest, "bad_request");
        (await LoginOkAsync(carol, carolPassword)).RequiresWorkspaceSelection.ShouldBeTrue();

        // In Alpha, Carol is a Member: she may list people but not manage them.
        LoginResponseDto inAlpha = await LoginOkAsync(carol, carolPassword, Alpha);
        inAlpha.FullName.ShouldBe("Carol in Alpha");
        inAlpha.Roles.Select(r => r.Name).ShouldBe(["Member"]);
        inAlpha.Permissions.ShouldBe([Permissions.Platform.UsersRead]);
        inAlpha.Products.ShouldBeEmpty();
        (await Client.SendWithBearerAsync(HttpMethod.Get, UsersBaseUrl, null, inAlpha.AccessToken))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        (await Client.SendWithBearerAsync(HttpMethod.Post, UsersBaseUrl, new { email = "x@example.com", fullName = "X" }, inAlpha.AccessToken))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // In Beta, the same person is an Accountant: ERP finance, no user directory.
        LoginResponseDto inBeta = await SelectWorkspaceOkAsync(inAlpha.AccessToken, Beta);
        inBeta.FullName.ShouldBe("Carol in Beta");
        inBeta.Roles.Select(r => r.Name).ShouldBe(["Accountant"]);
        inBeta.Permissions.ShouldBe([Permissions.Erp.FinanceManage, Permissions.Erp.FinanceRead]);
        inBeta.Products.ShouldBe([ProductCodes.Erp]);
        (await Client.SendWithBearerAsync(HttpMethod.Get, UsersBaseUrl, null, inBeta.AccessToken))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // Alpha's roles are invisible to Beta and vice versa.
        HttpResponseMessage alphaRoles = await Client.SendWithBearerAsync(HttpMethod.Get, RolesUrl, null, alphaAdmin.AccessToken);
        (await ReadAsync<List<RoleDto>>(alphaRoles)).Select(r => r.Name).ShouldBe(["Administrator", "Member"]);
        HttpResponseMessage betaRoleFromAlpha = await Client.SendWithBearerAsync(
            HttpMethod.Get, $"{RolesUrl}/{accountant.Id}", null, alphaAdmin.AccessToken);
        await ShouldBeProblemAsync(betaRoleFromAlpha, HttpStatusCode.NotFound, "not_found");

        // Beta removes Carol; her Alpha membership is untouched and she lands there directly.
        (await Client.SendWithBearerAsync(HttpMethod.Delete, $"{UsersBaseUrl}/{carolInBeta.Id}", null, betaAdmin.AccessToken))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        LoginResponseDto afterRemoval = await LoginOkAsync(carol, carolPassword);
        afterRemoval.RequiresWorkspaceSelection.ShouldBeFalse();
        afterRemoval.CompanyName.ShouldBe(Alpha);
        afterRemoval.Workspaces.Select(w => w.CompanyName).ShouldBe([Alpha]);
        await ShouldBeProblemAsync(await SelectWorkspaceAsync(afterRemoval.AccessToken, Beta), HttpStatusCode.Forbidden, "forbidden");

        // Deactivating her in Alpha hides Alpha from her workspace list as well.
        (await Client.SendWithBearerAsync(HttpMethod.Patch, $"{UsersBaseUrl}/{afterRemoval.UserId}", new { isActive = false }, alphaAdmin.AccessToken))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        await ShouldBeProblemAsync(await LoginAsync(carol, carolPassword), HttpStatusCode.Forbidden, "forbidden");
        (await Client.SendWithBearerAsync(HttpMethod.Get, UsersBaseUrl, null, afterRemoval.AccessToken))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ProductAccess_FollowsEachCompanysSubscriptions()
    {
        // The same owner runs Alpha (ERP + LMS + EMR) and Beta (ERP only).
        await RegisterCompanyAsync(Alpha, Owner, null, ProductCodes.Erp, ProductCodes.Lms, ProductCodes.Emr);
        await ActivateAccountAsync(Owner, OwnerPassword);
        await RegisterCompanyAsync(Beta, Owner, null, ProductCodes.Erp);

        LoginResponseDto alpha = await LoginOkAsync(Owner, OwnerPassword, Alpha);
        LoginResponseDto beta = await LoginOkAsync(Owner, OwnerPassword, Beta);

        // Administrator in both, yet only Alpha's administrator gets LMS and EMR.
        MyAccessDto alphaAccess = await GetMyAccessAsync(alpha.AccessToken);
        alphaAccess.Products.ShouldAllBe(p => p.Subscribed && p.Accessible);
        alphaAccess.Permissions.ShouldContain(Permissions.Lms.CoursesManage);
        alphaAccess.Permissions.ShouldContain(Permissions.Emr.PatientsManage);

        MyAccessDto betaAccess = await GetMyAccessAsync(beta.AccessToken);
        ProductStates(betaAccess).ShouldBe(["emr:-:-", "erp:subscribed:accessible", "lms:-:-"]);
        betaAccess.Permissions.ShouldContain(Permissions.Erp.FinanceManage);
        betaAccess.Permissions.ShouldNotContain(p => p.StartsWith("lms.", StringComparison.Ordinal) || p.StartsWith("emr.", StringComparison.Ordinal));

        // Beta cannot build a role around a product it has not bought.
        HttpResponseMessage lmsRole = await CreateRoleAsync(beta.AccessToken, "Teacher", Permissions.Lms.CoursesManage);
        await ShouldBeProblemAsync(lmsRole, HttpStatusCode.BadRequest, "bad_request");
        (await ReadJsonAsync(lmsRole)).GetProperty("detail").GetString().ShouldNotBeNull().ShouldContain("LMS");

        HttpResponseMessage catalog = await Client.SendWithBearerAsync(HttpMethod.Get, PermissionCatalogUrl, null, beta.AccessToken);
        List<PermissionGroupDto> groups = await ReadAsync<List<PermissionGroupDto>>(catalog);
        groups.Single(g => g.ProductCode == ProductCodes.Lms).Subscribed.ShouldBeFalse();
        groups.Single(g => g.ProductCode == ProductCodes.Erp).Subscribed.ShouldBeTrue();

        // In Alpha, a Teacher role (LMS only) gives Erin exactly the LMS product.
        RoleDto teacher = await CreateRoleOkAsync(alpha.AccessToken, "Teacher", Permissions.Lms.CoursesRead, Permissions.Lms.CoursesManage);
        await InviteUserAsync(alpha.AccessToken, "erin@example.com", "Erin Teacher", teacher.Id);
        LoginResponseDto erin = await ActivateAndLoginAsync("erin@example.com", "ErinPass@2026");
        erin.Products.ShouldBe([ProductCodes.Lms]);

        // The operator cancels Alpha's LMS: the very same tokens lose LMS on the next request.
        Guid alphaId = await GetTenantIdAsync(Alpha);
        (await SendAsOperatorAsync(HttpMethod.Delete, SubscriptionPath(alphaId, ProductCodes.Lms))).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        MyAccessDto erinAfterCancel = await GetMyAccessAsync(erin.AccessToken);
        erinAfterCancel.Permissions.ShouldBeEmpty();
        erinAfterCancel.Products.Single(p => p.Code == ProductCodes.Lms).Subscribed.ShouldBeFalse();
        (await GetMyAccessAsync(alpha.AccessToken)).Permissions.ShouldNotContain(Permissions.Lms.CoursesManage);

        // The role keeps its permissions, so renewing restores access without any role edits.
        HttpResponseMessage renew = await SendAsOperatorAsync(
            HttpMethod.Put, SubscriptionPath(alphaId, ProductCodes.Lms), new { expiresAt = DateTime.UtcNow.AddYears(1) });
        renew.StatusCode.ShouldBe(HttpStatusCode.OK);
        SubscriptionDto renewed = await ReadAsync<SubscriptionDto>(renew);
        renewed.IsActive.ShouldBeTrue();
        renewed.ExpiresAt.ShouldNotBeNull();
        (await GetMyAccessAsync(erin.AccessToken)).Permissions.ShouldBe([Permissions.Lms.CoursesManage, Permissions.Lms.CoursesRead]);

        // Beta buys LMS: its Administrator gets LMS at once and may now build LMS roles.
        Guid betaId = await GetTenantIdAsync(Beta);
        (await SendAsOperatorAsync(HttpMethod.Put, SubscriptionPath(betaId, ProductCodes.Lms), new { })).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetMyAccessAsync(beta.AccessToken)).Permissions.ShouldContain(Permissions.Lms.CoursesManage);
        (await CreateRoleAsync(beta.AccessToken, "Teacher", Permissions.Lms.CoursesManage)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // The new product list reaches the token at the next sign-in / switch.
        LoginResponseDto betaAgain = await SelectWorkspaceOkAsync(beta.AccessToken, Beta);
        ClaimValues(betaAgain.AccessToken, "products").ShouldBe([ProductCodes.Erp, ProductCodes.Lms]);
    }

    [Fact]
    public async Task PlatformOperatorApi_RequiresTheApiKey()
    {
        Guid tenantId = await CreateTenantAsync(ProductCodes.Erp);

        (await SendAsOperatorAsync(HttpMethod.Get, OperatorTenantsUrl, apiKey: null)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await SendAsOperatorAsync(HttpMethod.Get, OperatorTenantsUrl, apiKey: "wrong-key")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // A company administrator's access token is not an operator credential.
        (await Client.SendAsTenantAsync(HttpMethod.Get, OperatorTenantsUrl, null, tenantId)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        HttpResponseMessage tenants = await SendAsOperatorAsync(HttpMethod.Get, OperatorTenantsUrl);
        tenants.StatusCode.ShouldBe(HttpStatusCode.OK);
        TenantSummaryDto tenant = (await ReadAsync<List<TenantSummaryDto>>(tenants)).Single(t => t.TenantId == tenantId);
        tenant.Products.ShouldBe([ProductCodes.Erp]);

        HttpResponseMessage unknownProduct = await SendAsOperatorAsync(HttpMethod.Put, SubscriptionPath(tenantId, "crm"), new { });
        await ShouldBeProblemAsync(unknownProduct, HttpStatusCode.BadRequest, "validation_error");

        HttpResponseMessage platform = await SendAsOperatorAsync(HttpMethod.Put, SubscriptionPath(tenantId, ProductCodes.Platform), new { });
        await ShouldBeProblemAsync(platform, HttpStatusCode.BadRequest, "validation_error");

        HttpResponseMessage unknownTenant = await SendAsOperatorAsync(HttpMethod.Put, SubscriptionPath(Guid.NewGuid(), ProductCodes.Erp), new { });
        await ShouldBeProblemAsync(unknownTenant, HttpStatusCode.NotFound, "not_found");

        // The public catalog lists only products a company can buy.
        HttpResponseMessage products = await Client.GetAsync(new Uri(ProductsUrl, UriKind.Relative));
        (await ReadAsync<List<ProductDto>>(products)).Select(p => p.Code)
            .ShouldBe([ProductCodes.Erp, ProductCodes.Lms, ProductCodes.Emr]);
    }

    [Fact]
    public async Task Company_AlwaysKeepsAnActiveAdministrator()
    {
        await RegisterCompanyAsync(Alpha, Owner);
        LoginResponseDto owner = await ActivateAndLoginAsync(Owner, OwnerPassword);
        string self = $"{UsersBaseUrl}/{owner.UserId}";

        HttpResponseMessage demote = await Client.SendWithBearerAsync(
            HttpMethod.Patch, self, new { roleIds = new[] { MemberRoleId } }, owner.AccessToken);
        await ShouldBeProblemAsync(demote, HttpStatusCode.BadRequest, "bad_request");

        HttpResponseMessage deactivate = await Client.SendWithBearerAsync(
            HttpMethod.Patch, self, new { isActive = false }, owner.AccessToken);
        await ShouldBeProblemAsync(deactivate, HttpStatusCode.BadRequest, "bad_request");

        // With a second active Administrator the owner may step down.
        await InviteUserAsync(owner.AccessToken, "deputy@example.com", "Deputy", AdministratorRoleId);
        HttpResponseMessage stepDown = await Client.SendWithBearerAsync(
            HttpMethod.Patch, self, new { roleIds = new[] { MemberRoleId } }, owner.AccessToken);
        stepDown.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Permissions follow on the next request - the old token can no longer manage users.
        (await Client.SendWithBearerAsync(HttpMethod.Post, UsersBaseUrl, new { email = "y@example.com", fullName = "Y" }, owner.AccessToken))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Roles_SystemRolesAreReadOnly_AndCustomRolesAreValidated()
    {
        Guid tenantId = await CreateTenantAsync(ProductCodes.Erp);

        HttpResponseMessage list = await Client.SendAsTenantAsync(HttpMethod.Get, RolesUrl, null, tenantId);
        List<RoleDto> roles = await ReadAsync<List<RoleDto>>(list);
        RoleDto administrator = roles.Single(r => r.Id == AdministratorRoleId);
        administrator.IsSystem.ShouldBeTrue();
        administrator.GrantsAllPermissions.ShouldBeTrue();
        administrator.UserCount.ShouldBe(1);

        HttpResponseMessage editSystem = await Client.SendAsTenantAsync(
            HttpMethod.Put, $"{RolesUrl}/{MemberRoleId}", new { name = "Member", permissions = Array.Empty<string>() }, tenantId);
        await ShouldBeProblemAsync(editSystem, HttpStatusCode.BadRequest, "bad_request");

        HttpResponseMessage deleteSystem = await Client.SendAsTenantAsync(HttpMethod.Delete, $"{RolesUrl}/{AdministratorRoleId}", null, tenantId);
        await ShouldBeProblemAsync(deleteSystem, HttpStatusCode.BadRequest, "bad_request");

        HttpResponseMessage unknownPermission = await Client.SendAsTenantAsync(
            HttpMethod.Post, RolesUrl, new { name = "Ghost", permissions = new[] { "erp.ghosts.summon" } }, tenantId);
        await ShouldHaveValidationErrorAsync(unknownPermission, "Permissions", "Unknown permission(s): erp.ghosts.summon.");

        HttpResponseMessage created = await Client.SendAsTenantAsync(
            HttpMethod.Post, RolesUrl, new { name = "Storekeeper", permissions = new[] { Permissions.Erp.InventoryManage } }, tenantId);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        RoleDto storekeeper = await ReadAsync<RoleDto>(created);

        HttpResponseMessage duplicate = await Client.SendAsTenantAsync(
            HttpMethod.Post, RolesUrl, new { name = "STOREKEEPER", permissions = Array.Empty<string>() }, tenantId);
        await ShouldBeProblemAsync(duplicate, HttpStatusCode.Conflict, "conflict");

        // A role still held by someone cannot be deleted; once unassigned it can.
        HttpResponseMessage assign = await Client.SendAsTenantAsync(
            HttpMethod.Patch,
            $"{UsersBaseUrl}/{TenantHttpClientExtensions.TestMemberUserId}",
            new { roleIds = new[] { storekeeper.Id } },
            tenantId);
        assign.StatusCode.ShouldBe(HttpStatusCode.OK);

        HttpResponseMessage deleteAssigned = await Client.SendAsTenantAsync(HttpMethod.Delete, $"{RolesUrl}/{storekeeper.Id}", null, tenantId);
        await ShouldBeProblemAsync(deleteAssigned, HttpStatusCode.Conflict, "conflict");

        await Client.SendAsTenantAsync(
            HttpMethod.Patch,
            $"{UsersBaseUrl}/{TenantHttpClientExtensions.TestMemberUserId}",
            new { roleIds = new[] { MemberRoleId } },
            tenantId);
        (await Client.SendAsTenantAsync(HttpMethod.Delete, $"{RolesUrl}/{storekeeper.Id}", null, tenantId))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Members cannot see or manage roles.
        (await Client.SendAsTenantAsync(HttpMethod.Get, RolesUrl, null, tenantId, TenantHttpClientExtensions.MemberPersona))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Client.SendAsTenantAsync(HttpMethod.Post, RolesUrl, new { name = "X", permissions = Array.Empty<string>() }, tenantId, TenantHttpClientExtensions.MemberPersona))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static IEnumerable<string> ProductStates(MyAccessDto access) =>
        access.Products
            .OrderBy(p => p.Code, StringComparer.Ordinal)
            .Select(p => $"{p.Code}:{(p.Subscribed ? "subscribed" : "-")}:{(p.Accessible ? "accessible" : "-")}");
}
