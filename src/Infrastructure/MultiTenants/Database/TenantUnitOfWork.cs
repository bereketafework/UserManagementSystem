// =============================================================================
// FILE    : TenantUnitOfWork.cs
// LAYER   : Infrastructure -> MultiTenants -> Database
// PURPOSE : Implements ITenantUnitOfWork AND owns the request's TenantDbContext.
// WHY     : The DbContext is created LAZILY (first use) through
//           TenantDbContextFactory, so endpoints that never touch tenant data
//           never open a tenant connection. Repositories receive this class
//           and use `_unitOfWork.DbContext`, which guarantees that all
//           repositories in one request share ONE DbContext / ONE transaction.
//           Transactions + domain events come from UnitOfWorkBase.
// LIFETIME: Scoped (one instance per HTTP request / message). Disposed by
//           the DI scope, which also disposes the DbContext it created.
// =============================================================================
using Application.Abstractions.Interfaces;
using Infrastructure.Common.Database;
using Infrastructure.MultiTenants.Database.Services;
using MediatR;
using OutboxMessageEntity = Application.Abstractions.Messaging.OutboxMessage;

namespace Infrastructure.MultiTenants.Database;

public sealed class TenantUnitOfWork(TenantDbContextFactory factory, IPublisher publisher)
    : UnitOfWorkBase<TenantDbContext>(publisher), ITenantUnitOfWork, IDisposable, IAsyncDisposable
{
    private TenantDbContext? _dbContext;

    public TenantDbContext DbContext => _dbContext ??= factory.Create();

    protected override TenantDbContext Context => DbContext;

    public async Task AddToOutboxAsync(OutboxMessageEntity message, CancellationToken ct = default)
    {
        await DbContext.OutboxMessages.AddAsync(message, ct);
    }

    public void DiscardPendingChanges()
    {
        _dbContext?.ChangeTracker.Clear();
    }

    public void Dispose()
    {
        Transaction?.Dispose();
        _dbContext?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await DisposeTransactionAsync();

        if (_dbContext is not null)
        {
            await _dbContext.DisposeAsync();
        }
    }
}
