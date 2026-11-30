// =============================================================================
// FILE    : UnitOfWorkBase.cs
// LAYER   : Infrastructure -> Common -> Database
// PURPOSE : Shared IUnitOfWork implementation for any EF Core DbContext:
//             - Begin / Commit / Rollback of ONE explicit transaction
//             - SaveChanges
//             - Domain-event dispatch: events raised by BaseEntity instances
//               are collected on SaveChanges and published through MediatR
//               (wrapped in DomainEventNotification<T>) only AFTER the data is
//               durable - right after SaveChanges when no transaction is open,
//               otherwise right after Commit. Rollback discards them.
// WHY     : Central and tenant units of work behave identically; only the way
//           they obtain their DbContext differs (injected vs. created lazily),
//           which is why `Context` is abstract.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Abstractions.Messaging;
using Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.Common.Database;

public abstract class UnitOfWorkBase<TContext>(IPublisher publisher) : IUnitOfWork
    where TContext : DbContext
{
    private readonly List<IDomainEvent> _pendingDomainEvents = [];

    protected abstract TContext Context { get; }

    protected IDbContextTransaction? Transaction { get; private set; }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        Transaction ??= await Context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        CollectDomainEvents();
        int affectedRows = await Context.SaveChangesAsync(cancellationToken);

        if (Transaction is null)
        {
            await DispatchDomainEventsAsync(cancellationToken);
        }

        return affectedRows;
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (Transaction is null)
        {
            return;
        }

        await Transaction.CommitAsync(cancellationToken);
        await DisposeTransactionAsync();
        await DispatchDomainEventsAsync(cancellationToken);
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        _pendingDomainEvents.Clear();

        if (Transaction is null)
        {
            return;
        }

        await Transaction.RollbackAsync(cancellationToken);
        await DisposeTransactionAsync();
    }

    public async Task AddRangeAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        where T : class
    {
        await Context.Set<T>().AddRangeAsync(entities, cancellationToken);
    }

    protected async ValueTask DisposeTransactionAsync()
    {
        if (Transaction is not null)
        {
            await Transaction.DisposeAsync();
            Transaction = null;
        }
    }

    private void CollectDomainEvents()
    {
        foreach (BaseEntity entity in Context.ChangeTracker.Entries<BaseEntity>().Select(e => e.Entity))
        {
            _pendingDomainEvents.AddRange(entity.GetDomainEvents());
            entity.ClearDomainEvents();
        }
    }

    private async Task DispatchDomainEventsAsync(CancellationToken cancellationToken)
    {
        // Copy first: a handler may save again and add new events.
        IDomainEvent[] events = [.. _pendingDomainEvents];
        _pendingDomainEvents.Clear();

        foreach (IDomainEvent domainEvent in events)
        {
            await publisher.Publish(DomainEventNotification.Wrap(domainEvent), cancellationToken);
        }
    }
}
