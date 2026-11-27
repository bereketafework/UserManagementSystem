// =============================================================================
// FILE    : OrderCreatedEvent.cs
// LAYER   : Application -> MultiTenants -> Order -> Events   (SAMPLE FEATURE)
// PURPOSE : Integration-event CONTRACT published to RabbitMQ when an order is
//           created, plus the exchange / routing-key constants.
// WHY     : Other microservices react to events instead of reading our DB
//           (database-per-service rule). Contracts are versioned and must stay
//           backward compatible - add fields, never rename/remove them.
//           Constants avoid typos in routing keys across publisher/consumers.
// =============================================================================
namespace Application.MultiTenants.Order.Events;

public sealed record OrderCreatedEvent(
    Guid OrderId,
    Guid TenantId,
    string OrderNumber,
    decimal TotalAmount,
    DateTime OccurredAt);

public static class OrderEventRoutes
{
    public const string Exchange = "tenant-template-service-exchange";
    public const string OrderCreated = "template-service.order.created";
}
