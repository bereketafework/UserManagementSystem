// =============================================================================
// FILE    : AccountRepositories.cs
// LAYER   : Infrastructure -> Central -> Account
// PURPOSE : EF Core implementations of IUserAccountRepository and
//           ITenantMembershipRepository (CENTRAL database). They never call
//           SaveChanges - ICentralUnitOfWork commits.
// =============================================================================
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Infrastructure.Central.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Central.Account;

public sealed class UserAccountRepository(CentralDbContext context) : IUserAccountRepository
{
    private DbSet<UserAccountEntity> Accounts => context.Set<UserAccountEntity>();

    public Task<UserAccountEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Accounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public Task<UserAccountEntity?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        string normalized = UserAccountEntity.NormalizeEmail(email);
        return Accounts.FirstOrDefaultAsync(a => a.Email == normalized, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, UserAccountEntity>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, UserAccountEntity>();
        }

        return await Accounts.AsNoTracking()
            .Where(a => ids.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, cancellationToken);
    }

    public async Task AddAsync(UserAccountEntity entity, CancellationToken cancellationToken = default)
    {
        await Accounts.AddAsync(entity, cancellationToken);
    }

    public Task UpdateAsync(UserAccountEntity entity, CancellationToken cancellationToken = default)
    {
        Accounts.Update(entity);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(UserAccountEntity entity, CancellationToken cancellationToken = default)
    {
        Accounts.Remove(entity);
        return Task.CompletedTask;
    }
}

public sealed class TenantMembershipRepository(CentralDbContext context) : ITenantMembershipRepository
{
    private DbSet<TenantMembershipEntity> Memberships => context.Set<TenantMembershipEntity>();

    public Task<TenantMembershipEntity?> GetAsync(Guid userAccountId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        return Memberships.FirstOrDefaultAsync(
            m => m.UserAccountId == userAccountId && m.TenantId == tenantId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<WorkspaceMembership>> ListActiveWorkspacesAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default)
    {
        return await (
                from membership in Memberships.AsNoTracking()
                join tenant in context.Tenants.AsNoTracking() on membership.TenantId equals tenant.TenantId
                where membership.UserAccountId == userAccountId
                      && membership.IsActive
                      && tenant.Status == TenantStatus.Active
                orderby tenant.DisplayName
                select new WorkspaceMembership(tenant.TenantId, tenant.DisplayName))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(TenantMembershipEntity entity, CancellationToken cancellationToken = default)
    {
        await Memberships.AddAsync(entity, cancellationToken);
    }

    public Task UpdateAsync(TenantMembershipEntity entity, CancellationToken cancellationToken = default)
    {
        Memberships.Update(entity);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(TenantMembershipEntity entity, CancellationToken cancellationToken = default)
    {
        Memberships.Remove(entity);
        return Task.CompletedTask;
    }
}
