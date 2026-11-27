// =============================================================================
// FILE    : OrderRepository.cs
// LAYER   : Infrastructure -> MultiTenants -> Order   (SAMPLE FEATURE)
// PURPOSE : EF Core implementation of IOrderRepository.
// WHY / RULES
//   - Receives TenantUnitOfWork (not the DbContext) -> every repository in the
//     request shares the SAME tenant DbContext and transaction.
//   - Read-only queries use AsNoTracking() for speed.
//   - Never calls SaveChanges (the handler commits via ITenantUnitOfWork).
//   - Soft-deleted rows are already excluded by TenantDbContext's filter.
// =============================================================================
using Domain.MultiTenants.Order;
using Infrastructure.MultiTenants.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.MultiTenants.Order;

public sealed class OrderRepository(TenantUnitOfWork unitOfWork) : IOrderRepository
{
    private DbSet<OrderEntity> Orders => unitOfWork.DbContext.Set<OrderEntity>();

    public Task<OrderEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public Task<bool> ExistsByOrderNumberAsync(string orderNumber, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        return Orders.AsNoTracking()
            .AnyAsync(o => o.OrderNumber == orderNumber && (excludeId == null || o.Id != excludeId), cancellationToken);
    }

    public async Task<(IReadOnlyList<OrderEntity> Items, int Total)> SearchPaginatedAsync(
        string? searchTerm,
        OrderStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<OrderEntity> query = Orders.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(o =>
                EF.Functions.ILike(o.OrderNumber, pattern) || EF.Functions.ILike(o.CustomerName, pattern));
        }

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        int total = await query.CountAsync(cancellationToken);

        List<OrderEntity> items = await query
            .OrderByDescending(o => o.OrderDate)
            .ThenBy(o => o.OrderNumber)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<OrderEntity> AddAsync(OrderEntity entity, CancellationToken cancellationToken = default)
    {
        await Orders.AddAsync(entity, cancellationToken);
        return entity;
    }

    public Task UpdateAsync(OrderEntity entity, CancellationToken cancellationToken = default)
    {
        Orders.Update(entity);
        return Task.CompletedTask;
    }
}
