// =============================================================================
// FILE    : OrdersControllerTests.cs
// LAYER   : tests -> WebApiTests -> Order   (SAMPLE - API/integration tests)
// PURPOSE : End-to-end checks of /orders through the real pipeline:
//             create -> 201 + get by id, validation error, duplicate -> 409,
//             soft delete -> 404 afterwards, missing auth -> 401.
// WHY     : Template for testing every new endpoint: arrange a tenant, call
//           the API like a real client, assert status code + body.
// NEEDS   : PostgreSQL (appsettings.Test.json) + generated migrations.
// =============================================================================
using System.Net;
using System.Net.Http.Json;
using Application.MultiTenants.Order;
using Shouldly;
using WebApiTests.Fixtures;
using WebApiTests.Helpers;
using WebApiTests.Infrastructure;

namespace WebApiTests.Order;

public sealed class OrdersControllerTests(TestWebApplicationFactory factory) : FunctionalTestBase(factory)
{
    private const string OrdersUrl = "/template-service/tenant/protected/api/v1/orders";

    private static object NewOrderBody(string orderNumber) => new
    {
        orderNumber,
        customerName = "Abebe Kebede",
        orderDate = DateTime.UtcNow,
        totalAmount = 1500.50m,
        notes = "integration test",
    };

    [Fact]
    public async Task Create_ThenGetById_ReturnsSameOrder()
    {
        Guid tenantId = await CreateTenantAsync();

        HttpResponseMessage createResponse = await Client.SendAsTenantAsync(HttpMethod.Post, OrdersUrl, NewOrderBody("ORD-100"), tenantId);
        createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        OrderDto? created = await createResponse.Content.ReadFromJsonAsync<OrderDto>(JsonTestOptions.Default);
        created.ShouldNotBeNull();

        HttpResponseMessage getResponse = await Client.SendAsTenantAsync(HttpMethod.Get, $"{OrdersUrl}/{created.Id}", null, tenantId);
        getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        OrderDto? fetched = await getResponse.Content.ReadFromJsonAsync<OrderDto>(JsonTestOptions.Default);
        fetched.ShouldNotBeNull();
        fetched.OrderNumber.ShouldBe("ORD-100");
    }

    [Fact]
    public async Task Create_WithMissingCustomer_ReturnsClientError()
    {
        Guid tenantId = await CreateTenantAsync();
        var body = new { orderNumber = "ORD-101", customerName = "", orderDate = DateTime.UtcNow, totalAmount = 10m };

        HttpResponseMessage response = await Client.SendAsTenantAsync(HttpMethod.Post, OrdersUrl, body, tenantId);

        ((int)response.StatusCode).ShouldBeInRange(400, 499);
    }

    [Fact]
    public async Task Create_DuplicateOrderNumber_ReturnsConflict()
    {
        Guid tenantId = await CreateTenantAsync();
        await Client.SendAsTenantAsync(HttpMethod.Post, OrdersUrl, NewOrderBody("ORD-102"), tenantId);

        HttpResponseMessage response = await Client.SendAsTenantAsync(HttpMethod.Post, OrdersUrl, NewOrderBody("ORD-102"), tenantId);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Delete_ThenGet_ReturnsNotFound()
    {
        Guid tenantId = await CreateTenantAsync();
        HttpResponseMessage createResponse = await Client.SendAsTenantAsync(HttpMethod.Post, OrdersUrl, NewOrderBody("ORD-103"), tenantId);
        OrderDto? created = await createResponse.Content.ReadFromJsonAsync<OrderDto>(JsonTestOptions.Default);
        created.ShouldNotBeNull();

        HttpResponseMessage deleteResponse = await Client.SendAsTenantAsync(HttpMethod.Delete, $"{OrdersUrl}/{created.Id}", null, tenantId);
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        HttpResponseMessage getResponse = await Client.SendAsTenantAsync(HttpMethod.Get, $"{OrdersUrl}/{created.Id}", null, tenantId);
        getResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_WithoutToken_ReturnsUnauthorized()
    {
        HttpResponseMessage response = await Client.GetAsync(new Uri(OrdersUrl, UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
