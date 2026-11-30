// =============================================================================
// FILE    : ITenantContextResolver.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Decides which tenant the current HTTP request belongs to.
// WHY     : Clients never send a tenant id. The tenant comes from exactly one
//           of two places:
//             - Protected endpoints: the `tenant_id` claim of the caller's JWT
//               (ResolveAsync, called by TenantContextMiddleware).
//             - Public sign-in endpoints: the company name in the request body.
//               The auth handlers look the company up and call ActivateTenant.
// IMPL    : Infrastructure/MultiTenants/Database/Services/HttpTenantContextResolver.cs
// =============================================================================
using Application.Abstractions.DTOs;
using Domain.Central.External.Tenant;

namespace Application.Abstractions.Interfaces;

public interface ITenantContextResolver
{
    /// <summary>Resolves the tenant from the authenticated caller's JWT `tenant_id` claim.</summary>
    Task<TenantContextDto> ResolveAsync(CancellationToken ct);

    /// <summary>Makes <paramref name="tenant"/> the active tenant for the rest of the current request.</summary>
    void ActivateTenant(TenantEntity tenant);
}
