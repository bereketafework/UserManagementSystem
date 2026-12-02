// =============================================================================
// FILE    : RoleRepository.cs
// LAYER   : Infrastructure -> MultiTenants -> Role
// PURPOSE : EF Core implementation of IRoleRepository in the tenant DB.
//           Soft-deleted roles are hidden by the TenantDbContext query filter.
// =============================================================================
using Domain.MultiTenants.Role;
using Domain.MultiTenants.User;
using Infrastructure.MultiTenants.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.MultiTenants.Role;

public sealed class RoleRepository(TenantUnitOfWork unitOfWork) : IRoleRepository
{
    private DbSet<RoleEntity> Roles => unitOfWork.DbContext.Set<RoleEntity>();

    private DbSet<UserEntity> Users => unitOfWork.DbContext.Set<UserEntity>();

    public async Task<IReadOnlyList<RoleEntity>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await Roles.AsNoTracking().ToListAsync(cancellationToken);
    }

    public Task<RoleEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Roles.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<RoleEntity>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        return await Roles.Where(r => ids.Contains(r.Id)).ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsByNameAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(name);

        // Exact, case-insensitive match (ILike would treat '%' and '_' as wildcards).
        string normalized = name.Trim().ToUpperInvariant();

#pragma warning disable CA1304, CA1311, CA1862 // translated to SQL upper(); culture overloads cannot be translated
        return Roles.AsNoTracking()
            .AnyAsync(r => r.Name.ToUpper() == normalized && (excludeId == null || r.Id != excludeId), cancellationToken);
#pragma warning restore CA1304, CA1311, CA1862
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountUsersPerRoleAsync(CancellationToken cancellationToken = default)
    {
        return await Users.AsNoTracking()
            .SelectMany(u => u.Roles.Select(r => r.Id))
            .GroupBy(roleId => roleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(row => row.RoleId, row => row.Count, cancellationToken);
    }

    public async Task AddAsync(RoleEntity entity, CancellationToken cancellationToken = default)
    {
        await Roles.AddAsync(entity, cancellationToken);
    }

    public Task UpdateAsync(RoleEntity entity, CancellationToken cancellationToken = default)
    {
        Roles.Update(entity);
        return Task.CompletedTask;
    }
}
