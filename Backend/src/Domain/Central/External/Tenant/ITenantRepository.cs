// =============================================================================
// FILE    : ITenantRepository.cs
// LAYER   : Domain -> Central -> External -> Tenant
// PURPOSE : Contract for reading/writing TenantEntity in the CENTRAL database.
// WHY     : Clean Architecture rule - repository INTERFACES live in Domain,
//           IMPLEMENTATIONS live in Infrastructure (TenantRepository.cs).
//           Handlers depend on this interface, so they never touch EF Core
//           directly and can be unit-tested with a fake.
// =============================================================================
namespace Domain.Central.External.Tenant;

public interface ITenantRepository
{
    Task AddAsync(TenantEntity entity, CancellationToken ct = default);

    Task<TenantEntity?> GetByIdAsync(Guid tenantId, CancellationToken ct = default);

    // Every tenant, ordered by display name. Read-only (not tracked).
    Task<IReadOnlyList<TenantEntity>> ListAsync(CancellationToken ct = default);

    // Exact, case-insensitive match on DisplayName (input is trimmed). Read-only (not tracked).
    Task<TenantEntity?> GetByDisplayNameAsync(string displayName, CancellationToken ct = default);

    Task<bool> ExistsByDisplayNameAsync(string displayName, CancellationToken ct = default);

    Task<bool> ExistsByDatabaseNameAsync(string databaseName, CancellationToken ct = default);

    // Next unique numeric identifier (database sequence - safe under concurrency).
    Task<int> NextIdentifierAsync(CancellationToken ct = default);

    Task UpdateAsync(TenantEntity entity, CancellationToken ct = default);

    Task DeleteAsync(TenantEntity entity, CancellationToken ct = default);
}
