// =============================================================================
// FILE    : IOutboxStore.cs
// LAYER   : Infrastructure -> Messaging
// PURPOSE : Outbox table operations against ANY database (central or a tenant),
//           identified by its connection string.
// WHY     : OutboxProcessor loops over every database, so it cannot use the
//           request-scoped DbContexts. IMPL: OutboxStore.cs
// =============================================================================
using Application.Abstractions.Messaging;

namespace Infrastructure.Messaging;

public interface IOutboxStore
{
    Task AddAsync(string connectionString, OutboxMessage message, CancellationToken ct);

    Task<List<OutboxMessage>> GetPendingAsync(string connectionString, int batchSize, int maxRetryCount, CancellationToken ct);

    Task MarkProcessedAsync(string connectionString, Guid id, CancellationToken ct);

    Task IncrementRetryAsync(string connectionString, Guid id, string error, CancellationToken ct);
}
