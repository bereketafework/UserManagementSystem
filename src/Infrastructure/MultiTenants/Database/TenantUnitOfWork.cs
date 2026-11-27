// =============================================================================
// FILE    : TenantUnitOfWork.cs
// LAYER   : Infrastructure -> MultiTenants -> Database
// PURPOSE : Implements ITenantUnitOfWork AND owns the request's TenantDbContext.
// WHY     : The DbContext is created LAZILY (first use) through
//           TenantDbContextFactory, so endpoints that never touch tenant data
//           never open a tenant connection. Repositories receive this class
//           and use `_unitOfWork.DbContext`, which guarantees that all
//           repositories in one request share ONE DbContext / ONE transaction.
// LIFETIME: Scoped (one instance per HTTP request / message). Disposed by
//           the DI scope, which also disposes the DbContext it created.
// =============================================================================
using Application.Abstractions.Interfaces;
using Infrastructure.MultiTenants.Database.Services;
using Microsoft.EntityFrameworkCore.Storage;
using OutboxMessageEntity = HST.Common.Messaging.Models.OutboxMessage;

namespace Infrastructure.MultiTenants.Database;

public sealed class TenantUnitOfWork(TenantDbContextFactory factory) : ITenantUnitOfWork, IDisposable, IAsyncDisposable
{
    private TenantDbContext? _dbContext;
    private IDbContextTransaction? _transaction;

    public TenantDbContext DbContext => _dbContext ??= factory.Create();

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        _transaction ??= await DbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task AddToOutboxAsync(OutboxMessageEntity message, CancellationToken ct = default)
    {
        await DbContext.Set<OutboxMessageEntity>().AddAsync(message, ct);
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return DbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            return;
        }

        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            return;
        }

        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public void DiscardPendingChanges()
    {
        _dbContext?.ChangeTracker.Clear();
    }

    public async Task AddRangeAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        where T : class
    {
        await DbContext.Set<T>().AddRangeAsync(entities, cancellationToken);
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _dbContext?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
        }

        if (_dbContext is not null)
        {
            await _dbContext.DisposeAsync();
        }
    }
}
