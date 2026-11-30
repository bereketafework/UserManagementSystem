// =============================================================================
// FILE    : MassTransitOutboxMessagePublisher.cs
// LAYER   : Infrastructure -> Messaging
// PURPOSE : Sends ONE outbox row to RabbitMQ:
//             1. resolves the payload CLR type from OutboxMessage.Type
//             2. deserializes OutboxMessage.Data into it
//             3. wraps it in IntegrationEvent<TPayload>
//             4. sends it to the row's TOPIC exchange with the row's routing
//                key (MessageId = OutboxMessage.Id for consumer idempotency)
// WHY     : Exchange + routing key are data on the row, so one publisher
//           serves every event type without per-event code.
// =============================================================================
using System.Text.Json;
using Application.Abstractions.Messaging;
using MassTransit;

namespace Infrastructure.Messaging;

public sealed class MassTransitOutboxMessagePublisher(ISendEndpointProvider sendEndpointProvider)
{
    public async Task PublishAsync(OutboxMessage message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(message);

        Type payloadType = Type.GetType(message.Type, throwOnError: false)
            ?? throw new InvalidOperationException($"Outbox payload type '{message.Type}' could not be resolved.");

        object payload = JsonSerializer.Deserialize(message.Data, payloadType, OutboxMessage.SerializerOptions)
            ?? throw new InvalidOperationException($"Outbox message '{message.Id}' has an empty payload.");

        Type envelopeType = typeof(IntegrationEvent<>).MakeGenericType(payloadType);
        object envelope = Activator.CreateInstance(
            envelopeType,
            payload,
            message.TenantId,
            message.IsCentral,
            message.Id,
            message.OccurredAt)!;

        ISendEndpoint endpoint = await sendEndpointProvider.GetSendEndpoint(
            new Uri($"exchange:{message.ExchangeName}?type=topic"));

        await endpoint.Send(
            envelope,
            envelopeType,
            Pipe.Execute<SendContext>(context =>
            {
                context.MessageId = message.Id;
                context.SetRoutingKey(message.RoutingKey);
            }),
            ct);
    }
}
