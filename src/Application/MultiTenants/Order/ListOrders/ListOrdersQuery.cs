// =============================================================================
// FILE    : ListOrdersQuery.cs
// LAYER   : Application -> MultiTenants -> Order -> ListOrders
// PURPOSE : Paged + searchable + filterable list query.
// WHY     : Every list endpoint is paginated and returns the shared
//           PaginatedResponseDto<T> (Abstractions/DTOs) so all front-ends can use
//           one table/pager component.
// =============================================================================
using Application.Abstractions.DTOs;
using Domain.MultiTenants.Order;
using MediatR;

namespace Application.MultiTenants.Order.ListOrders;

public sealed record ListOrdersQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    OrderStatus? Status = null) : IRequest<PaginatedResponseDto<OrderDto>>;
