// =============================================================================
// FILE    : ITenantExecutionContext.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Runs an async operation inside a specific tenant context when
//           handling central requests (such as seeding a newly registered
//           company's first admin user right after provisioning its DB).
// IMPL    : Infrastructure/MultiTenants/Database/Services/TenantExecutionContext.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public interface ITenantExecutionContext
{
    Task ExecuteInTenantAsync(Guid tenantId, Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
}
