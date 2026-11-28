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
using Application.Abstractions.Interfaces;
using Application.Abstractions.Messaging;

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
            await outboxStore.AddAsync(centralConnection, OutboxMessage.Create(message, exchangeName, routingKey, null), ct);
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
            await outboxStore.AddAsync(tenantConnection, OutboxMessage.Create(message, exchangeName, routingKey, tenantId), ct);
        }
    }
}
