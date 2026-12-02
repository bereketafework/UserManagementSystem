// =============================================================================
// FILE    : IRoleRepository.cs
// LAYER   : Domain -> MultiTenants -> Role
// PURPOSE : Repository contract for roles in the current tenant database.
//           Never calls SaveChanges; ITenantUnitOfWork controls transactions.
// =============================================================================
namespace Domain.MultiTenants.Role;

public interface IRoleRepository
{
    Task<IReadOnlyList<RoleEntity>> ListAsync(CancellationToken cancellationToken = default);

    Task<RoleEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoleEntity>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default);

    // Number of (not removed) users holding each role.
    Task<IReadOnlyDictionary<Guid, int>> CountUsersPerRoleAsync(CancellationToken cancellationToken = default);

    Task AddAsync(RoleEntity entity, CancellationToken cancellationToken = default);

    Task UpdateAsync(RoleEntity entity, CancellationToken cancellationToken = default);
}
