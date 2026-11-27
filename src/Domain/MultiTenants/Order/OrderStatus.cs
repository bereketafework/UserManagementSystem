// =============================================================================
// FILE    : OrderStatus.cs
// LAYER   : Domain -> MultiTenants -> Order   (SAMPLE FEATURE)
// PURPOSE : Lifecycle states of an order.
// WHY     : Enums used by an entity live next to the entity in Domain.
//           Stored as int in the DB (see OrderConfiguration) and as string in
//           JSON (JsonStringEnumConverter in WebAPIDependencyInjection).
// TIP     : Give every member an explicit value - reordering then can never
//           silently change data already stored in the database.
// =============================================================================
namespace Domain.MultiTenants.Order;

public enum OrderStatus
{
    Draft = 0,
    Submitted = 1,
    Completed = 2,
    Cancelled = 3,
}
