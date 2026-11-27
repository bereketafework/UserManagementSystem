// =============================================================================
// FILE    : CreateOrderRequest.cs
// LAYER   : WebAPI -> MultiTenants -> Contracts -> Order
// PURPOSE : HTTP request body for POST /orders (the public API contract).
// WHY     : Contracts are separate from Commands so the API can evolve
//           (versioning, renamed JSON fields, extra metadata) without touching
//           the Application layer, and Application types never leak HTTP
//           concerns. Field names must match the SDD / endpoint document.
// =============================================================================
namespace WebAPI.MultiTenants.Contracts.Order;

public sealed class CreateOrderRequest
{
    public required string OrderNumber { get; init; }

    public required string CustomerName { get; init; }

    public required DateTime OrderDate { get; init; }

    public required decimal TotalAmount { get; init; }

    public string? Notes { get; init; }
}
