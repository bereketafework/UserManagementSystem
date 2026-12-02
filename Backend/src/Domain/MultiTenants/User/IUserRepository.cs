// =============================================================================
// FILE    : IUserRepository.cs
// LAYER   : Domain -> MultiTenants -> User
// PURPOSE : Repository contract for UserEntity in the current tenant database.
//           Every read includes the user's roles. Never calls SaveChanges;
//           ITenantUnitOfWork controls transactions.
// =============================================================================
namespace Domain.MultiTenants.User;

public interface IUserRepository
{
    Task<UserEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Also returns a removed (soft-deleted) user, so a re-invite can restore it.
    Task<UserEntity?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<UserEntity> Items, int Total)> SearchPaginatedAsync(
        string? searchTerm,
        Guid? roleId,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    // Active users holding the role, optionally ignoring one user.
    Task<int> CountActiveWithRoleAsync(Guid roleId, Guid? excludeUserId = null, CancellationToken cancellationToken = default);

    Task<UserEntity> AddAsync(UserEntity entity, CancellationToken cancellationToken = default);

    Task UpdateAsync(UserEntity entity, CancellationToken cancellationToken = default);
}
