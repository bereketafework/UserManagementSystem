// =============================================================================
// FILE    : UserRepository.cs
// LAYER   : Infrastructure -> MultiTenants -> User
// PURPOSE : EF Core implementation of IUserRepository in the tenant DB.
//           Every read includes the user's roles.
// =============================================================================
using Domain.MultiTenants.User;
using Infrastructure.MultiTenants.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.MultiTenants.User;

public sealed class UserRepository(TenantUnitOfWork unitOfWork) : IUserRepository
{
    private DbSet<UserEntity> Users => unitOfWork.DbContext.Set<UserEntity>();

    public Task<UserEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public Task<UserEntity?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Users.IgnoreQueryFilters()
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<(IReadOnlyList<UserEntity> Items, int Total)> SearchPaginatedAsync(
        string? searchTerm,
        Guid? roleId,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<UserEntity> query = Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(u =>
                EF.Functions.ILike(u.Email, pattern) || EF.Functions.ILike(u.FullName, pattern));
        }

        if (roleId.HasValue)
        {
            query = query.Where(u => u.Roles.Any(r => r.Id == roleId.Value));
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        int total = await query.CountAsync(cancellationToken);

        List<UserEntity> items = await query
            .Include(u => u.Roles)
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Email)
            .ThenBy(u => u.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<int> CountActiveWithRoleAsync(Guid roleId, Guid? excludeUserId = null, CancellationToken cancellationToken = default)
    {
        return Users.AsNoTracking()
            .CountAsync(
                u => u.IsActive
                     && u.Roles.Any(r => r.Id == roleId)
                     && (excludeUserId == null || u.Id != excludeUserId),
                cancellationToken);
    }

    public async Task<UserEntity> AddAsync(UserEntity entity, CancellationToken cancellationToken = default)
    {
        await Users.AddAsync(entity, cancellationToken);
        return entity;
    }

    public Task UpdateAsync(UserEntity entity, CancellationToken cancellationToken = default)
    {
        // Users are loaded tracked, so the change tracker already sees the changes.
        // DbSet.Update would also mark every reachable role as modified (and re-stamp its audit
        // columns), so it is used only for an entity that is not tracked yet.
        if (unitOfWork.DbContext.Entry(entity).State == EntityState.Detached)
        {
            Users.Update(entity);
        }

        return Task.CompletedTask;
    }
}
