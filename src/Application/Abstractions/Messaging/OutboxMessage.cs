// =============================================================================
// FILE    : OutboxMessage.cs
// LAYER   : Application -> Abstractions -> Messaging
// PURPOSE : One row of the Outbox table (exists in the central DB AND in every
//           tenant DB). Holds a serialized integration event plus where to
//           publish it (exchange + routing key).
// WHY     : Outbox pattern - the event is INSERTED in the same transaction as
//           the business data, then Infrastructure/Messaging/OutboxProcessor
//           publishes it to RabbitMQ and sets ProcessedAt. Result: an event is
//           never lost and never published for data that was rolled back.
// USAGE   : OutboxMessage.Create(new OrderCreatedEvent(...), exchange,
//                                routingKey, tenantId)
//           then ITenantUnitOfWork.AddToOutboxAsync(message, ct).
// MAPPING : Infrastructure/{Central,MultiTenants}/OutboxMessage/OutboxConfiguration.cs
// =============================================================================
using System.Text.Json;

namespace Application.Abstractions.Messaging;

public sealed class OutboxMessage
{
    // Used for BOTH serialization (here) and deserialization (OutboxProcessor).
    public static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public Guid Id { get; set; }

    // Assembly-qualified CLR type of the payload, used to deserialize Data.
    public string Type { get; set; } = string.Empty;

    // JSON payload.
    public string Data { get; set; } = string.Empty;

    // Null for central events.
    public Guid? TenantId { get; set; }

    public bool IsCentral { get; set; }

    public string ExchangeName { get; set; } = string.Empty;

    public string RoutingKey { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; }

    public DateTime? ProcessedAt { get; set; }

    public int RetryCount { get; set; }

    public string? Error { get; set; }

    // tenantId == null -> CENTRAL event, otherwise an event of that tenant.
    public static OutboxMessage Create<T>(T payload, string exchangeName, string routingKey, Guid? tenantId)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentException.ThrowIfNullOrWhiteSpace(exchangeName);
        ArgumentException.ThrowIfNullOrWhiteSpace(routingKey);

        Type payloadType = payload.GetType();

        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            Type = payloadType.AssemblyQualifiedName
                ?? throw new InvalidOperationException($"Type '{payloadType}' has no assembly-qualified name."),
            Data = JsonSerializer.Serialize(payload, payloadType, SerializerOptions),
            TenantId = tenantId,
            IsCentral = tenantId is null,
            ExchangeName = exchangeName,
            RoutingKey = routingKey,
            OccurredAt = DateTime.UtcNow,
        };
    }
}
