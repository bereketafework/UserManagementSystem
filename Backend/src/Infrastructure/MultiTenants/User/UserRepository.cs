// =============================================================================
// FILE    : UserRepository.cs
// LAYER   : Infrastructure -> MultiTenants -> User
// PURPOSE : EF Core implementation of IUserRepository in the tenant DB.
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
        return Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public Task<UserEntity?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        string normalized = UserEntity.NormalizeEmail(email);
        return Users.FirstOrDefaultAsync(u => u.Email == normalized, cancellationToken);
    }

    public Task<bool> ExistsByEmailAsync(string email, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        string normalized = UserEntity.NormalizeEmail(email);
        return Users.AsNoTracking()
            .AnyAsync(u => u.Email == normalized && (excludeId == null || u.Id != excludeId), cancellationToken);
    }

    public async Task<(IReadOnlyList<UserEntity> Items, int Total)> SearchPaginatedAsync(
        string? searchTerm,
        UserRole? role,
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

        if (role.HasValue)
        {
            query = query.Where(u => u.Role == role.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        int total = await query.CountAsync(cancellationToken);

        List<UserEntity> items = await query
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Email)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<UserEntity> AddAsync(UserEntity entity, CancellationToken cancellationToken = default)
    {
        await Users.AddAsync(entity, cancellationToken);
        return entity;
    }

    public Task UpdateAsync(UserEntity entity, CancellationToken cancellationToken = default)
    {
        Users.Update(entity);
        return Task.CompletedTask;
    }
}
