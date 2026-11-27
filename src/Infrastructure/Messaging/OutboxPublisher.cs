// =============================================================================
// FILE    : OutboxPublisher.cs
// LAYER   : Infrastructure -> Messaging
// PURPOSE : Implements IOutboxPublisher: serialises an event and inserts it
//           into the Central outbox, or into the outbox of one / several / all
//           tenant databases.
// WHY     : Lets a handler broadcast an event (e.g. "config changed" for all
//           tenants) without knowing connection strings. NOTE: it writes in its
//           OWN DbContext - for "data + event in one transaction" use
//           ITenantUnitOfWork.AddToOutboxAsync instead.
// =============================================================================
using System.Text.Json;
using Application.Abstractions.Interfaces;
using HST.Common.Messaging.Abstractions;
using HST.Common.Messaging.Models;

namespace Infrastructure.Messaging;

public sealed class OutboxPublisher(
    IOutboxStore outboxStore,
    IDatabaseConnectionResolver connectionResolver) : IOutboxPublisher
{
    public async Task PublishAsync<T>(
        T message,
        string routingKey,
        string exchangeName,
        Guid[]? tenantIds = null,
        bool sendToAllTenants = false,
        bool isCentralEvent = false,
        CancellationToken ct = default)
        where T : class
    {
        if (isCentralEvent)
        {
            string centralConnection = await connectionResolver.GetCurrentConnectionAsync(null, true, ct);
            await outboxStore.AddAsync(centralConnection, CreateMessage(message, routingKey, exchangeName, null), ct);
            return;
        }

        List<Guid> targetTenantIds = [];
        if (sendToAllTenants)
        {
            IEnumerable<(Guid TenantId, string ConnectionString)> allTenants =
                await connectionResolver.GetTenantConnectionsAsync(ct);
            targetTenantIds.AddRange(allTenants.Select(t => t.TenantId));
        }
        else if (tenantIds is { Length: > 0 })
        {
            targetTenantIds.AddRange(tenantIds);
        }
        else
        {
            throw new InvalidOperationException("No tenant IDs specified and sendToAllTenants is false.");
        }

        foreach (Guid tenantId in targetTenantIds)
        {
            string tenantConnection = await connectionResolver.GetCurrentConnectionAsync(tenantId, false, ct);
            await outboxStore.AddAsync(tenantConnection, CreateMessage(message, routingKey, exchangeName, tenantId), ct);
        }
    }

    private static OutboxMessage CreateMessage<T>(T message, string routingKey, string exchangeName, Guid? tenantId)
        where T : class
    {
        return new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = typeof(T).AssemblyQualifiedName!,
            Data = JsonSerializer.Serialize(message),
            TenantId = tenantId ?? Guid.Empty,
            IsCentral = tenantId is null,
            RoutingKey = routingKey,
            ExchangeName = exchangeName,
            OccurredAt = DateTime.UtcNow,
        };
    }
}
