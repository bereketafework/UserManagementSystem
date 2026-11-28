// =============================================================================
// FILE    : BuildingBlocksTests.cs
// LAYER   : tests -> WebApiTests -> Common   (pure unit tests, no database)
// PURPOSE : Verifies the template's own building blocks:
//             - GlobalExceptionHandler maps each typed exception to the right
//               HTTP status + ProblemDetails body
//             - PaginatedResponseDto.Create page maths
//             - OutboxMessage.Create serializes a payload that can be read back
// WHY     : These replace former shared libraries, so they get their own
//           fast tests that run anywhere.
// =============================================================================
using System.Text.Json;
using Application.Abstractions.DTOs;
using Application.Abstractions.Messaging;
using Application.MultiTenants.Order.Events;
using Domain.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using WebAPI.Middleware;

namespace WebApiTests.Common;

public sealed class BuildingBlocksTests
{
    public static TheoryData<Exception, int, string> ExceptionCases => new()
    {
        { new BadRequestException("bad"), StatusCodes.Status400BadRequest, "bad_request" },
        { new UnauthorizedException("who"), StatusCodes.Status401Unauthorized, "unauthorized" },
        { new ForbiddenException("no"), StatusCodes.Status403Forbidden, "forbidden" },
        { new NotFoundException("gone"), StatusCodes.Status404NotFound, "not_found" },
        { new ConflictException("dup"), StatusCodes.Status409Conflict, "conflict" },
        { new InvalidOperationException("secret detail"), StatusCodes.Status500InternalServerError, "internal_error" },
    };

    [Theory]
    [MemberData(nameof(ExceptionCases))]
    public async Task GlobalExceptionHandler_MapsExceptionToProblemDetails(Exception exception, int expectedStatus, string expectedCode)
    {
        (HttpContext context, GlobalExceptionHandler handler) = CreateHandler();

        bool handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        handled.ShouldBeTrue();
        context.Response.StatusCode.ShouldBe(expectedStatus);
        JsonElement body = await ReadBodyAsync(context);
        body.GetProperty("status").GetInt32().ShouldBe(expectedStatus);
        body.GetProperty("errorCode").GetString().ShouldBe(expectedCode);

        if (expectedStatus == StatusCodes.Status500InternalServerError)
        {
            body.GetProperty("detail").GetString()!.ShouldNotContain("secret detail");
        }
    }

    [Fact]
    public async Task GlobalExceptionHandler_ValidationException_ReturnsErrorsMap()
    {
        (HttpContext context, GlobalExceptionHandler handler) = CreateHandler();
        var exception = new ValidationException(new Dictionary<string, string[]>
        {
            ["CustomerName"] = ["CustomerName is required."],
        });

        await handler.TryHandleAsync(context, exception, CancellationToken.None);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        JsonElement body = await ReadBodyAsync(context);
        body.GetProperty("errorCode").GetString().ShouldBe("validation_error");
        body.GetProperty("errors").GetProperty("CustomerName")[0].GetString().ShouldBe("CustomerName is required.");
    }

    [Fact]
    public void PaginatedResponse_ComputesPageWindow()
    {
        var page = PaginatedResponseDto<int>.Create([11, 12, 13], totalCount: 23, pageNumber: 2, pageSize: 10);

        page.TotalPages.ShouldBe(3);
        page.From.ShouldBe(11);
        page.To.ShouldBe(13);

        var empty = PaginatedResponseDto<int>.Create([], totalCount: 0, pageNumber: 1, pageSize: 10);
        empty.From.ShouldBe(0);
        empty.To.ShouldBe(0);
        empty.TotalPages.ShouldBe(0);
    }

    [Fact]
    public void OutboxMessage_Create_RoundTripsPayload()
    {
        var tenantId = Guid.NewGuid();
        var payload = new OrderCreatedEvent(Guid.NewGuid(), tenantId, "ORD-1", 10.5m, DateTime.UtcNow);

        var message = OutboxMessage.Create(payload, OrderEventRoutes.Exchange, OrderEventRoutes.OrderCreated, tenantId);

        message.IsCentral.ShouldBeFalse();
        message.TenantId.ShouldBe(tenantId);
        Type payloadType = Type.GetType(message.Type).ShouldNotBeNull();
        object? restored = JsonSerializer.Deserialize(message.Data, payloadType, OutboxMessage.SerializerOptions);
        restored.ShouldBe(payload);

        OutboxMessage.Create(payload, "x", "y", tenantId: null).IsCentral.ShouldBeTrue();
    }

    private static (HttpContext Context, GlobalExceptionHandler Handler) CreateHandler()
    {
        ServiceProvider services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Path = "/test";
        context.Response.Body = new MemoryStream();

        var handler = new GlobalExceptionHandler(
            services.GetRequiredService<IProblemDetailsService>(),
            NullLogger<GlobalExceptionHandler>.Instance);

        return (context, handler);
    }

    private static async Task<JsonElement> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using JsonDocument document = await JsonDocument.ParseAsync(context.Response.Body);
        return document.RootElement.Clone();
    }
}
