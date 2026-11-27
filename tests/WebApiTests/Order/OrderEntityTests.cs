// =============================================================================
// FILE    : OrderEntityTests.cs
// LAYER   : tests -> WebApiTests -> Order   (SAMPLE - pure unit tests)
// PURPOSE : Verifies OrderEntity business rules WITHOUT a database:
//           creation, validation, PATCH update, allowed status transitions.
// WHY     : Domain rules are the most valuable code to test and the cheapest:
//           these run in milliseconds anywhere (no PostgreSQL needed).
// =============================================================================
using Domain.MultiTenants.Order;
using Shared.ExceptionHandler.Exceptions;
using Shouldly;

namespace WebApiTests.Order;

public sealed class OrderEntityTests
{
    private static OrderEntity NewOrder() =>
        OrderEntity.Create("ORD-1", "  Abebe  ", new DateTime(2026, 1, 1), 100m, null);

    [Fact]
    public void Create_ValidInput_StartsAsDraftWithTrimmedValues()
    {
        OrderEntity order = NewOrder();

        order.Status.ShouldBe(OrderStatus.Draft);
        order.CustomerName.ShouldBe("Abebe");
        order.OrderDate.Kind.ShouldBe(DateTimeKind.Utc);
        order.Id.ShouldNotBe(Guid.Empty);
    }

    [Theory]
    [InlineData("", "Customer", 10)]
    [InlineData("ORD-2", " ", 10)]
    [InlineData("ORD-3", "Customer", -1)]
    public void Create_InvalidInput_Throws(string orderNumber, string customer, decimal amount)
    {
        Should.Throw<BadRequestException>(() =>
            OrderEntity.Create(orderNumber, customer, DateTime.UtcNow, amount, null));
    }

    [Fact]
    public void Update_OnlyChangesProvidedFields()
    {
        OrderEntity order = NewOrder();

        order.Update(null, null, 250m, null);

        order.TotalAmount.ShouldBe(250m);
        order.CustomerName.ShouldBe("Abebe");
    }

    [Fact]
    public void ChangeStatus_FollowsAllowedTransitions()
    {
        OrderEntity order = NewOrder();

        order.ChangeStatus(OrderStatus.Submitted);
        order.ChangeStatus(OrderStatus.Completed);

        order.Status.ShouldBe(OrderStatus.Completed);
        Should.Throw<BadRequestException>(() => order.ChangeStatus(OrderStatus.Cancelled));
        Should.Throw<BadRequestException>(() => order.Update("New name", null, null, null));
    }

    [Fact]
    public void ChangeStatus_DraftToCompleted_IsRejected()
    {
        OrderEntity order = NewOrder();

        Should.Throw<BadRequestException>(() => order.ChangeStatus(OrderStatus.Completed));
    }
}
