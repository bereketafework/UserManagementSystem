// =============================================================================
// FILE    : OutboxProcessor.cs
// LAYER   : Infrastructure -> Messaging
// PURPOSE : Background service that, every OutboxProcessor:IntervalSeconds,
//           walks the CENTRAL database and every ACTIVE tenant database and
//           for each pending outbox row (oldest first, BatchSize at a time):
//             publish to RabbitMQ -> MarkProcessed
//             on failure          -> RetryCount++ and store the error
// WHY     : Second half of the Outbox pattern. Delivery is AT-LEAST-ONCE: if
//           the process dies between publish and MarkProcessed the row is sent
//           again, so consumers must be idempotent (use IntegrationEvent.EventId).
// NOTE    : One failing database / row never stops the others. When running
//           several replicas, enable it on one instance only (or add row
//           locking with FOR UPDATE SKIP LOCKED) to avoid duplicate sends.
// REGISTERED IN: RabbitMqConfiguration.AddRabbitMq (only when RabbitMQ AND
//                the processor are both enabled).
// =============================================================================
using Application.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Messaging;

public sealed class OutboxProcessor(
    IServiceScopeFactory scopeFactory,
    IOptions<OutboxProcessorOptions> options,
    ILogger<OutboxProcessor> logger) : BackgroundService
{
    private readonly OutboxProcessorOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, _options.IntervalSeconds)));

        try
        {
            do
            {
                try
                {
                    await ProcessAllDatabasesAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Outbox processing cycle failed.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    private async Task ProcessAllDatabasesAsync(CancellationToken ct)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        IDatabaseConnectionResolver resolver = scope.ServiceProvider.GetRequiredService<IDatabaseConnectionResolver>();
        IOutboxStore store = scope.ServiceProvider.GetRequiredService<IOutboxStore>();
        MassTransitOutboxMessagePublisher publisher = scope.ServiceProvider.GetRequiredService<MassTransitOutboxMessagePublisher>();

        List<string> connections = [await resolver.GetCentralConnectionAsync(ct)];
        connections.AddRange((await resolver.GetTenantConnectionsAsync(ct)).Select(t => t.ConnectionString));

        foreach (string connectionString in connections)
        {
            try
            {
                await ProcessDatabaseAsync(connectionString, store, publisher, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Outbox processing failed for one database; continuing with the next.");
            }
        }
    }

    private async Task ProcessDatabaseAsync(
        string connectionString,
        IOutboxStore store,
        MassTransitOutboxMessagePublisher publisher,
        CancellationToken ct)
    {
        List<OutboxMessage> pending = await store.GetPendingAsync(
            connectionString, _options.BatchSize, _options.MaxRetryCount, ct);

        foreach (OutboxMessage message in pending)
        {
            try
            {
                await publisher.PublishAsync(message, ct);
                await store.MarkProcessedAsync(connectionString, message.Id, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Publishing outbox message {MessageId} ({RoutingKey}) failed.", message.Id, message.RoutingKey);
                await store.IncrementRetryAsync(connectionString, message.Id, ex.Message, ct);
            }
        }
    }
}
