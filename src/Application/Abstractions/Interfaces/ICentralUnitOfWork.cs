// =============================================================================
// FILE    : ICentralUnitOfWork.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Transaction + SaveChanges for the CENTRAL database, plus writing an
//           outbox message in the SAME transaction.
// WHY     : Unit of Work pattern - a handler does several repository calls and
//           commits them once (all or nothing). Extends IUnitOfWork
//           (Begin/Commit/Rollback/SaveChanges/AddRange).
// IMPL    : Infrastructure/Central/Database/CentralUnitOfWork.cs
// =============================================================================
using Application.Abstractions.Messaging;

namespace Application.Abstractions.Interfaces;

public interface ICentralUnitOfWork : IUnitOfWork
{
    Task AddToOutboxAsync(OutboxMessage message, CancellationToken ct = default);
}
