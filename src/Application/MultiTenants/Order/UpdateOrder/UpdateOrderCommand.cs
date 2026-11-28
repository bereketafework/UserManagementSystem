// =============================================================================
// FILE    : UpdateOrderCommand.cs
// LAYER   : Application -> MultiTenants -> Order -> UpdateOrder
// PURPOSE : PATCH command - only non-null fields are changed.
// WHY     : The APIs use PATCH for partial updates, so clients send only what
//           changed. Status changes go through the entity's ChangeStatus rules.
// =============================================================================
using Domain.MultiTenants.Order;
using MediatR;

namespace Application.MultiTenants.Order.UpdateOrder;

public sealed record UpdateOrderCommand(
    Guid Id,
    string? CustomerName,
    DateTime? OrderDate,
    decimal? TotalAmount,
    string? Notes,
    OrderStatus? Status) : IRequest<OrderDto>;
