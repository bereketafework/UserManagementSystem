// =============================================================================
// FILE    : IOutboxPublisher.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Queue an integration event for one/many/all tenants, or a central
//           event, into the right Outbox table.
// WHY     : Use it when the event is NOT part of the handler's own transaction
//           (e.g. broadcast to all tenants). For "save data + publish event
//           atomically" prefer ITenantUnitOfWork.AddToOutboxAsync instead.
//           The HST OutboxProcessor background service later publishes the
//           rows to RabbitMQ via MassTransit.
// IMPL    : Infrastructure/Messaging/OutboxPublisher.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public interface IOutboxPublisher
{
    Task PublishAsync<T>(
        T message,
        string routingKey,
        string exchangeName,
        Guid[]? tenantIds = null,
        bool sendToAllTenants = false,
        bool isCentralEvent = false,
        CancellationToken ct = default)
        where T : class;
}
