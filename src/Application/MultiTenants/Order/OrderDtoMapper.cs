// =============================================================================
// FILE    : OrderDtoMapper.cs
// LAYER   : Application -> MultiTenants -> Order   (SAMPLE FEATURE)
// PURPOSE : Converts OrderEntity -> OrderDto (`order.ToDto()`).
// WHY     : The flow is "DTO -> Mapper -> Entity". Keeping the mapping in ONE
//           place means a new field is added once, not in every handler.
//           Hand-written mapping (no AutoMapper) = explicit, fast, debuggable.
// =============================================================================
using Domain.MultiTenants.Order;

namespace Application.MultiTenants.Order;

internal static class OrderDtoMapper
{
    public static OrderDto ToDto(this OrderEntity entity) => new(
        entity.Id,
        entity.OrderNumber,
        entity.CustomerName,
        entity.OrderDate,
        entity.TotalAmount,
        entity.Status,
        entity.Notes,
        entity.CreatedAt,
        entity.UpdatedAt);
}
