// =============================================================================
// FILE    : TenantsControllerTests.cs
// LAYER   : tests -> WebApiTests -> Central   (API/integration tests)
// PURPOSE : End-to-end checks of tenant administration:
//             register -> 201 Active + its database works (an order can be
//             created in it), duplicate name -> 409, invalid input -> 400,
//             non-admin -> 403, no token -> 401, suspend -> tenant calls 403,
//             re-activate -> tenant calls work again, list + get by id.
// NEEDS   : PostgreSQL (appsettings.Test.json / env vars).
// =============================================================================
using System.Net;
using System.Net.Http.Json;
using Application.Abstractions.DTOs;
using Application.Central.External.Tenant;
using Domain.Central.External.Tenant;
using Shouldly;
using WebApiTests.Fixtures;
using WebApiTests.Helpers;
using WebApiTests.Infrastructure;

namespace WebApiTests.Central;

public sealed class TenantsControllerTests(TestWebApplicationFactory factory) : FunctionalTestBase(factory)
{
    private const string TenantsUrl = "/template-service/central/protected/api/v1/tenants";
    private const string OrdersUrl = "/template-service/tenant/protected/api/v1/orders";
    private const string Admin = "admin";

    [Fact]
    public async Task Register_CreatesActiveTenantWithWorkingDatabase()
    {
        HttpResponseMessage response = await Client.SendWithRolesAsync(
            HttpMethod.Post, TenantsUrl, new { displayName = "Acme Trading", timeZone = "Africa/Addis_Ababa" }, Admin);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        TenantDto? tenant = await response.Content.ReadFromJsonAsync<TenantDto>(JsonTestOptions.Default);
        tenant.ShouldNotBeNull();
        tenant.Status.ShouldBe(TenantStatus.Active);
        tenant.DisplayName.ShouldBe("Acme Trading");
        tenant.TimeZone.ShouldBe("Africa/Addis_Ababa");
        tenant.DefaultLocale.ShouldBe("en-US");
        tenant.Identifier.ShouldBeGreaterThanOrEqualTo(1000);

        // The provisioned tenant database is usable straight away.
        HttpResponseMessage orderResponse = await Client.SendAsTenantAsync(
            HttpMethod.Post, OrdersUrl, NewOrderBody("ORD-T1"), tenant.TenantId);
        orderResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Register_DuplicateDisplayName_ReturnsConflict()
    {
        await RegisterAsync("Duplicate Co");

        HttpResponseMessage response = await Client.SendWithRolesAsync(
            HttpMethod.Post, TenantsUrl, new { displayName = "duplicate co" }, Admin);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_InvalidInput_ReturnsBadRequest()
    {
        HttpResponseMessage response = await Client.SendWithRolesAsync(
            HttpMethod.Post, TenantsUrl, new { displayName = "", timeZone = "Mars/Olympus_Mons" }, Admin);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_WithoutAdminRole_ReturnsForbidden()
    {
        HttpResponseMessage response = await Client.SendWithRolesAsync(
            HttpMethod.Post, TenantsUrl, new { displayName = "Not Allowed" });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task List_WithoutToken_ReturnsUnauthorized()
    {
        HttpResponseMessage response = await Client.GetAsync(new Uri(TenantsUrl, UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Suspend_BlocksTenantEndpoints_AndReactivateRestoresThem()
    {
        TenantDto tenant = await RegisterAsync("Suspend Me");

        HttpResponseMessage suspend = await Client.SendWithRolesAsync(
            HttpMethod.Patch, $"{TenantsUrl}/{tenant.TenantId}/status", new { status = "Suspended" }, Admin);
        suspend.StatusCode.ShouldBe(HttpStatusCode.OK);

        HttpResponseMessage blocked = await Client.SendAsTenantAsync(HttpMethod.Get, OrdersUrl, null, tenant.TenantId);
        blocked.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        HttpResponseMessage activate = await Client.SendWithRolesAsync(
            HttpMethod.Patch, $"{TenantsUrl}/{tenant.TenantId}/status", new { status = "Active" }, Admin);
        activate.StatusCode.ShouldBe(HttpStatusCode.OK);

        HttpResponseMessage allowed = await Client.SendAsTenantAsync(HttpMethod.Get, OrdersUrl, null, tenant.TenantId);
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ChangeStatus_BackToPending_ReturnsBadRequest()
    {
        TenantDto tenant = await RegisterAsync("No Pending");

        HttpResponseMessage response = await Client.SendWithRolesAsync(
            HttpMethod.Patch, $"{TenantsUrl}/{tenant.TenantId}/status", new { status = "Pending" }, Admin);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ListAndGetById_ReturnRegisteredTenant()
    {
        TenantDto tenant = await RegisterAsync("Listed Ltd");

        HttpResponseMessage listResponse = await Client.SendWithRolesAsync(
            HttpMethod.Get, $"{TenantsUrl}?search=listed&status=Active", null, Admin);
        listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        PaginatedResponseDto<TenantDto>? page =
            await listResponse.Content.ReadFromJsonAsync<PaginatedResponseDto<TenantDto>>(JsonTestOptions.Default);
        page.ShouldNotBeNull();
        page.Items.ShouldContain(t => t.TenantId == tenant.TenantId);

        HttpResponseMessage getResponse = await Client.SendWithRolesAsync(
            HttpMethod.Get, $"{TenantsUrl}/{tenant.TenantId}", null, Admin);
        getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        HttpResponseMessage missing = await Client.SendWithRolesAsync(
            HttpMethod.Get, $"{TenantsUrl}/{Guid.NewGuid()}", null, Admin);
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private async Task<TenantDto> RegisterAsync(string displayName)
    {
        HttpResponseMessage response = await Client.SendWithRolesAsync(
            HttpMethod.Post, TenantsUrl, new { displayName }, Admin);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        TenantDto? tenant = await response.Content.ReadFromJsonAsync<TenantDto>(JsonTestOptions.Default);
        return tenant.ShouldNotBeNull();
    }

    private static object NewOrderBody(string orderNumber) => new
    {
        orderNumber,
        customerName = "Tenant Test",
        orderDate = DateTime.UtcNow,
        totalAmount = 10m,
    };
}
