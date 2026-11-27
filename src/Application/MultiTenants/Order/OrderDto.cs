// =============================================================================
// FILE    : OrderDto.cs
// LAYER   : Application -> MultiTenants -> Order   (SAMPLE FEATURE)
// PURPOSE : The shape of an order RETURNED by handlers (and by the API).
// WHY     : Never expose Domain entities outside the Application layer - a DTO
//           decouples the API response from the database model, hides
//           internal fields and keeps the contract stable.
//           Shared DTOs of a feature sit at the feature root; DTOs used by a
//           single use case sit inside that use-case folder.
// =============================================================================
using Domain.MultiTenants.Order;

namespace Application.MultiTenants.Order;

public sealed record OrderDto(
    Guid Id,
    string OrderNumber,
    string CustomerName,
    DateTime OrderDate,
    decimal TotalAmount,
    OrderStatus Status,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
