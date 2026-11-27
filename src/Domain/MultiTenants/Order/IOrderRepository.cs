// =============================================================================
// FILE    : IOrderRepository.cs
// LAYER   : Domain -> MultiTenants -> Order   (SAMPLE FEATURE)
// PURPOSE : Data-access CONTRACT for orders (what the business needs, not how
//           it is stored).
// WHY     : Handlers in Application depend on this interface; the EF Core
//           implementation is Infrastructure/MultiTenants/Order/OrderRepository.cs
//           and is registered in TenantDbConfiguration.AddTenantDb().
// RULES   : Repositories do NOT call SaveChanges - the handler decides when to
//           commit through ITenantUnitOfWork (one transaction per use case).
// =============================================================================
namespace Domain.MultiTenants.Order;

public interface IOrderRepository
{
    Task<OrderEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByOrderNumberAsync(string orderNumber, Guid? excludeId = null, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<OrderEntity> Items, int Total)> SearchPaginatedAsync(
        string? searchTerm,
        OrderStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<OrderEntity> AddAsync(OrderEntity entity, CancellationToken cancellationToken = default);

    Task UpdateAsync(OrderEntity entity, CancellationToken cancellationToken = default);
}
