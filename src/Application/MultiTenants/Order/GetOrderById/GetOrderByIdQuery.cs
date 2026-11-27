// =============================================================================
// FILE    : GetOrderByIdQuery.cs
// LAYER   : Application -> MultiTenants -> Order -> GetOrderById
// PURPOSE : CQRS query = "read one order". Queries NEVER change data.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Order.GetOrderById;

public sealed record GetOrderByIdQuery(Guid Id) : IRequest<OrderDto>;
