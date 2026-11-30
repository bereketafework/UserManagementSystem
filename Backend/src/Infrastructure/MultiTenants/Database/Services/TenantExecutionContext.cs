// =============================================================================
// FILE    : TenantExecutionContext.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : Temporarily binds a tenant context (via AsyncLocal) so central
//           workflows such as public company registration can write the
//           initial admin user into the newly provisioned tenant database.
// =============================================================================
using Application.Abstractions.DTOs;
using Application.Abstractions.Interfaces;

namespace Infrastructure.MultiTenants.Database.Services;

public sealed class TenantExecutionContext : ITenantExecutionContext
{
    public async Task ExecuteInTenantAsync(
        Guid tenantId,
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        TenantContextAccessor.SetTenantContext(new TenantContextDto
        {
            TenantId = tenantId,
        });

        try
        {
            await action(cancellationToken);
        }
        finally
        {
            TenantContextAccessor.ClearTenantContext();
        }
    }
}
