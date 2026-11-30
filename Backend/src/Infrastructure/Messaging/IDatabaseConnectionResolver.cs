// =============================================================================
// FILE    : IDatabaseConnectionResolver.cs
// LAYER   : Infrastructure -> Messaging
// PURPOSE : Tells the outbox publisher / processor which databases exist:
//           the central DB, all ACTIVE tenant DBs, or one specific DB.
// IMPL    : DatabaseConnectionResolver.cs
// =============================================================================
namespace Infrastructure.Messaging;

public interface IDatabaseConnectionResolver
{
    Task<string> GetCentralConnectionAsync(CancellationToken ct);

    Task<IEnumerable<(Guid TenantId, string ConnectionString)>> GetTenantConnectionsAsync(CancellationToken ct);

    Task<string> GetCurrentConnectionAsync(Guid? tenantId, bool isCentral, CancellationToken ct);
}
