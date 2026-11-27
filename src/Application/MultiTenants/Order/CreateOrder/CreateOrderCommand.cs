// =============================================================================
// FILE    : CreateOrderCommand.cs
// LAYER   : Application -> MultiTenants -> Order -> CreateOrder
// PURPOSE : CQRS command = "create a new order" with the input values.
// WHY     : A `sealed record` is immutable and gets value equality for free.
//           `IRequest<OrderDto>` tells MediatR which handler to call and what
//           it returns. The controller maps the HTTP contract
//           (CreateOrderRequest) into this command.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Order.CreateOrder;

public sealed record CreateOrderCommand(
    string OrderNumber,
    string CustomerName,
    DateTime OrderDate,
    decimal TotalAmount,
    string? Notes) : IRequest<OrderDto>;
