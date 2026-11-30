// =============================================================================
// FILE    : IUserRepository.cs
// LAYER   : Domain -> MultiTenants -> User
// PURPOSE : Repository contract for managing UserEntity in a tenant database.
//           Never calls SaveChanges; ITenantUnitOfWork controls transactions.
// =============================================================================
namespace Domain.MultiTenants.User;

public interface IUserRepository
{
    Task<UserEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<UserEntity?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(string email, Guid? excludeId = null, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<UserEntity> Items, int Total)> SearchPaginatedAsync(
        string? searchTerm,
        UserRole? role,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<UserEntity> AddAsync(UserEntity entity, CancellationToken cancellationToken = default);

    Task UpdateAsync(UserEntity entity, CancellationToken cancellationToken = default);
}
