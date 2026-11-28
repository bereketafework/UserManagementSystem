// =============================================================================
// FILE    : IUnitOfWork.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Base transaction contract shared by ICentralUnitOfWork and
//           ITenantUnitOfWork.
// USAGE   : await unitOfWork.BeginTransactionAsync(ct);
//           try { ...repository calls...; await unitOfWork.SaveChangesAsync(ct);
//                 await unitOfWork.CommitAsync(ct); }
//           catch { await unitOfWork.RollbackAsync(ct); throw; }
//           A single SaveChangesAsync without Begin/Commit is also fine - EF
//           Core wraps one SaveChanges in its own transaction.
// EVENTS  : Domain events raised by entities are published AFTER the commit
//           (or after SaveChanges when no explicit transaction is open), and
//           are discarded on rollback.
// IMPL    : Infrastructure/Common/Database/UnitOfWorkBase.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task CommitAsync(CancellationToken cancellationToken = default);

    Task RollbackAsync(CancellationToken cancellationToken = default);

    Task AddRangeAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        where T : class;
}
