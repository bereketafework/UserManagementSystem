// =============================================================================
// FILE    : ITenantUnitOfWork.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Transaction + SaveChanges for the CURRENT TENANT database, plus an
//           atomic outbox write.
// WHY     : Same as ICentralUnitOfWork but for tenant data. Use it in every
//           MultiTenants handler that changes data:
//             await unitOfWork.BeginTransactionAsync(ct);
//             ... repository calls ... AddToOutboxAsync(...)
//             await unitOfWork.SaveChangesAsync(ct);
//             await unitOfWork.CommitAsync(ct);    // RollbackAsync on error
// IMPL    : Infrastructure/MultiTenants/Database/TenantUnitOfWork.cs
// =============================================================================
using HST.Common.Database;
using HST.Common.Messaging.Models;

namespace Application.Abstractions.Interfaces;

public interface ITenantUnitOfWork : IUnitOfWork
{
    Task AddToOutboxAsync(OutboxMessage message, CancellationToken ct = default);

    // Detaches tracked entities so a rolled-back write is not retried by a later SaveChanges in the same scope.
    void DiscardPendingChanges();
}
