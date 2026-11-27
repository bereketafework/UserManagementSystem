// =============================================================================
// FILE    : UpdateOrderRequest.cs
// LAYER   : WebAPI -> MultiTenants -> Contracts -> Order
// PURPOSE : HTTP request body for PATCH /orders/{id}. All fields optional -
//           only the fields sent are updated.
// =============================================================================
using Domain.MultiTenants.Order;

namespace WebAPI.MultiTenants.Contracts.Order;

public sealed class UpdateOrderRequest
{
    public string? CustomerName { get; init; }

    public DateTime? OrderDate { get; init; }

    public decimal? TotalAmount { get; init; }

    public string? Notes { get; init; }

    public OrderStatus? Status { get; init; }
}
