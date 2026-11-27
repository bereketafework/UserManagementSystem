// =============================================================================
// FILE    : CentralUnitOfWork.cs
// LAYER   : Infrastructure -> Central -> Database
// PURPOSE : Implements ICentralUnitOfWork on top of HST UnitOfWork<TContext>
//           (Begin/Commit/Rollback/SaveChanges + domain-event dispatch after
//           commit) and adds AddToOutboxAsync for central events.
// WHY     : Reuses the shared HST implementation instead of re-writing
//           transaction handling in every service.
// =============================================================================
using Application.Abstractions.Interfaces;
using HST.Common.Database;
using MediatR;
using OutboxMessageEntity = HST.Common.Messaging.Models.OutboxMessage;

namespace Infrastructure.Central.Database;

public sealed class CentralUnitOfWork : UnitOfWork<CentralDbContext>, ICentralUnitOfWork
{
    private readonly CentralDbContext _dbContext;

    public CentralUnitOfWork(CentralDbContext dbContext, IMediator mediator)
        : base(dbContext, mediator)
    {
        _dbContext = dbContext;
    }

    public async Task AddToOutboxAsync(OutboxMessageEntity message, CancellationToken ct = default)
    {
        await _dbContext.Set<OutboxMessageEntity>().AddAsync(message, ct);
    }
}
