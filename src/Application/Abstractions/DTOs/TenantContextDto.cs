// =============================================================================
// FILE    : TenantContextDto.cs
// LAYER   : Application -> Abstractions -> DTOs
// PURPOSE : Holds "which tenant is this request for?" (TenantId + SubTenantId).
// WHY     : TenantContextMiddleware resolves the tenant once per request and
//           stores this object in HttpContext.Items. TenantContextAccessor
//           then exposes it as ITenantContext to any class that needs it.
// =============================================================================
using Application.Abstractions.Interfaces;

namespace Application.Abstractions.DTOs;

public sealed class TenantContextDto : ITenantContext
{
    public Guid TenantId { get; init; }

    public Guid SubTenantId { get; init; }
}
