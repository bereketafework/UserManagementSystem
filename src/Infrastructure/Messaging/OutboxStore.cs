// =============================================================================
// FILE    : OutboxStore.cs
// LAYER   : Infrastructure -> Messaging
// PURPOSE : Implements HST IOutboxStore - the database operations the HST
//           OutboxProcessor needs: add, get pending batch, mark processed,
//           increment retry. Works against ANY connection string (central or
//           any tenant).
// WHY     : The processor loops over all databases, so it cannot use the
//           request-scoped TenantDbContext; this class opens the right
//           DbContext per call and disposes it afterwards.
// =============================================================================
using HST.Common.Messaging.Abstractions;
using HST.Common.Messaging.Models;
using Infrastructure.Central.Database;
using Infrastructure.MultiTenants.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Messaging;

public sealed class OutboxStore(IServiceScopeFactory scopeFactory) : IOutboxStore
{
    public Task AddAsync(string connectionString, OutboxMessage message, CancellationToken ct)
    {
        return ExecuteAsync(connectionString, async db =>
        {
            await db.Set<OutboxMessage>().AddAsync(message, ct);
            await db.SaveChangesAsync(ct);
            return true;
        });
    }

    public Task<List<OutboxMessage>> GetPendingAsync(
        string connectionString,
        int batchSize,
        int maxRetryCount,
        CancellationToken ct)
    {
        return ExecuteAsync(connectionString, db => db.Set<OutboxMessage>()
            .Where(x => x.ProcessedAt == null && x.RetryCount < maxRetryCount)
            .OrderBy(x => x.OccurredAt)
            .Take(batchSize)
            .ToListAsync(ct));
    }

    public Task MarkProcessedAsync(string connectionString, Guid id, CancellationToken ct)
    {
        return ExecuteAsync(connectionString, async db =>
        {
            OutboxMessage? message = await db.Set<OutboxMessage>().FindAsync([id], ct);
            if (message is not null)
            {
                message.ProcessedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
            }

            return true;
        });
    }

    public Task IncrementRetryAsync(string connectionString, Guid id, string error, CancellationToken ct)
    {
        return ExecuteAsync(connectionString, async db =>
        {
            OutboxMessage? message = await db.Set<OutboxMessage>().FindAsync([id], ct);
            if (message is not null)
            {
                // Rows reaching OutboxProcessor:MaxRetryCount are no longer picked up by GetPendingAsync.
                message.RetryCount++;
                message.Error = error;
                await db.SaveChangesAsync(ct);
            }

            return true;
        });
    }

    private async Task<T> ExecuteAsync<T>(string connectionString, Func<DbContext, Task<T>> action)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        CentralDbContext centralDb = scope.ServiceProvider.GetRequiredService<CentralDbContext>();

        if (string.Equals(connectionString, centralDb.Database.GetConnectionString(), StringComparison.Ordinal))
        {
            return await action(centralDb);
        }

        DbContextOptions<TenantDbContext> options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var tenantDb = new TenantDbContext(options);
        return await action(tenantDb);
    }
}
