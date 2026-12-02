// =============================================================================
// FILE    : CrossDatabaseTransaction.cs
// LAYER   : Application -> Common
// PURPOSE : Runs work that writes to the CENTRAL database (accounts,
//           memberships) and the current TENANT database (users, roles) with
//           one transaction on each side.
// ORDER   : PostgreSQL databases cannot share a transaction, so the commits are
//           ordered: central first, then tenant. If the tenant commit fails
//           after the central one succeeded, only an account / membership
//           without a tenant user is left behind; a retry of the same action
//           finds and reuses those rows, and selecting such a workspace is
//           refused because the tenant database stays the authority.
// =============================================================================
using Application.Abstractions.Interfaces;

namespace Application.Common;

internal static class CrossDatabaseTransaction
{
    // `work` stages the changes; `beforeCommit` (e.g. sending an email) runs only after
    // both databases accepted them, and a failure there still rolls both back.
    public static async Task ExecuteAsync(
        ICentralUnitOfWork centralUnitOfWork,
        ITenantUnitOfWork tenantUnitOfWork,
        Func<Task> work,
        Func<Task>? beforeCommit,
        CancellationToken cancellationToken)
    {
        await centralUnitOfWork.BeginTransactionAsync(cancellationToken);
        await tenantUnitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await work();
            await centralUnitOfWork.SaveChangesAsync(cancellationToken);
            await tenantUnitOfWork.SaveChangesAsync(cancellationToken);

            if (beforeCommit is not null)
            {
                await beforeCommit();
            }

            await centralUnitOfWork.CommitAsync(cancellationToken);
            await tenantUnitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await centralUnitOfWork.RollbackAsync(cancellationToken);
            await tenantUnitOfWork.RollbackAsync(cancellationToken);
            tenantUnitOfWork.DiscardPendingChanges();
            throw;
        }
    }
}
