// =============================================================================
// FILE    : ITenantContextResolver.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Figures out the tenant of an incoming HTTP request and validates it.
// WHY     : Resolution order is JWT claim `tenant_id` first, then header
//           `X-Tenant-Id` (copilot-instructions "Tenant Resolution").
// IMPL    : Infrastructure/MultiTenants/Database/Services/HttpTenantContextResolver.cs
// USED BY : WebAPI/Middleware/TenantContextMiddleware.cs
// =============================================================================
using Application.Abstractions.DTOs;

namespace Application.Abstractions.Interfaces;

public interface ITenantContextResolver
{
    Task<TenantContextDto> ResolveAsync(CancellationToken ct);
}
