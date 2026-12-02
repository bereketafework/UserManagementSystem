// =============================================================================
// FILE    : IAccountRepositories.cs
// LAYER   : Domain -> Central -> Account
// PURPOSE : Repository contracts for global accounts and company memberships
//           (CENTRAL database). Implementations never call SaveChanges;
//           ICentralUnitOfWork controls transactions.
// =============================================================================
namespace Domain.Central.Account;

// A company the account can enter, as shown in the workspace picker.
public sealed record WorkspaceMembership(Guid TenantId, string CompanyName);

public interface IUserAccountRepository
{
    Task<UserAccountEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<UserAccountEntity?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, UserAccountEntity>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    Task AddAsync(UserAccountEntity entity, CancellationToken cancellationToken = default);

    Task UpdateAsync(UserAccountEntity entity, CancellationToken cancellationToken = default);

    Task DeleteAsync(UserAccountEntity entity, CancellationToken cancellationToken = default);
}

public interface ITenantMembershipRepository
{
    Task<TenantMembershipEntity?> GetAsync(Guid userAccountId, Guid tenantId, CancellationToken cancellationToken = default);

    // Active memberships of ACTIVE companies, ordered by company name.
    Task<IReadOnlyList<WorkspaceMembership>> ListActiveWorkspacesAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default);

    Task AddAsync(TenantMembershipEntity entity, CancellationToken cancellationToken = default);

    Task UpdateAsync(TenantMembershipEntity entity, CancellationToken cancellationToken = default);

    Task DeleteAsync(TenantMembershipEntity entity, CancellationToken cancellationToken = default);
}
