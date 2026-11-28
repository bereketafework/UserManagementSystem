// =============================================================================
// FILE    : IntegrationEvent.cs
// LAYER   : Infrastructure -> Messaging
// PURPOSE : The envelope EVERY integration event travels in on RabbitMQ:
//             Data       : the event payload (e.g. OrderCreatedEvent)
//             TenantId   : tenant the event belongs to (null = central)
//             IsCentral  : true for service-wide events
//             EventId    : = OutboxMessage.Id, use it for idempotency
//             OccurredAt : when the business fact happened (UTC)
// WHY     : Consumers always get tenant context + an id to de-duplicate on,
//           without every payload repeating those fields.
// CONSUME : public sealed class X : IConsumer<IntegrationEvent<SomethingHappened>>
// =============================================================================
namespace Infrastructure.Messaging;

public sealed record IntegrationEvent<T>(
    T Data,
    Guid? TenantId,
    bool IsCentral,
    Guid EventId,
    DateTime OccurredAt)
    where T : class;
