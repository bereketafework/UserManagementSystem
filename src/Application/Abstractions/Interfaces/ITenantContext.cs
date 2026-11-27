// =============================================================================
// FILE    : ITenantContext.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Read-only access to the CURRENT tenant for the running request or
//           background job.
// WHY     : Handlers need the tenant id (e.g. to stamp outbox events) without
//           knowing whether it came from a JWT, a header or a message.
// IMPL    : Infrastructure/MultiTenants/Database/Services/TenantContextAccessor.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public interface ITenantContext
{
    Guid TenantId { get; }

    Guid SubTenantId { get; }
}
