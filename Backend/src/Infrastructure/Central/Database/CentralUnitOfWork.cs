// =============================================================================
// FILE    : CentralUnitOfWork.cs
// LAYER   : Infrastructure -> Central -> Database
// PURPOSE : Implements ICentralUnitOfWork on top of UnitOfWorkBase
//           (Begin/Commit/Rollback/SaveChanges + domain-event dispatch after
//           commit) and adds AddToOutboxAsync for central events.
// WHY     : Transaction handling is written once in UnitOfWorkBase; this class
//           only supplies the (DI-injected) CentralDbContext.
// =============================================================================
using Application.Abstractions.Interfaces;
using Infrastructure.Common.Database;
using MediatR;
using OutboxMessageEntity = Application.Abstractions.Messaging.OutboxMessage;

namespace Infrastructure.Central.Database;

public sealed class CentralUnitOfWork(CentralDbContext dbContext, IPublisher publisher)
    : UnitOfWorkBase<CentralDbContext>(publisher), ICentralUnitOfWork
{
    protected override CentralDbContext Context => dbContext;

    public async Task AddToOutboxAsync(OutboxMessageEntity message, CancellationToken ct = default)
    {
        await dbContext.OutboxMessages.AddAsync(message, ct);
    }
}
