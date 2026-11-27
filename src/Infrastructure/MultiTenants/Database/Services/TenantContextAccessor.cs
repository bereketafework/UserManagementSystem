// =============================================================================
// FILE    : TenantContextAccessor.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : Implements ITenantContext - returns the tenant of the current flow.
// SOURCES : 1. HttpContext.Items (set by TenantContextMiddleware per request)
//           2. AsyncLocal value  (set by background jobs / message consumers
//              with SetTenantContext(...) because they have no HttpContext)
// WHY     : The same handler code works for HTTP requests AND background work.
// RULE    : Always call ClearTenantContext() in a finally block after
//           SetTenantContext() in background code.
// =============================================================================
using Application.Abstractions.DTOs;
using Application.Abstractions.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.MultiTenants.Database.Services;

public sealed class TenantContextAccessor(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    private static readonly AsyncLocal<TenantContextDto?> AsyncLocalContext = new();

    public Guid TenantId => Context.TenantId;

    public Guid SubTenantId => Context.SubTenantId;

    private TenantContextDto Context
    {
        get
        {
            if (httpContextAccessor.HttpContext?.Items[nameof(TenantContextDto)] is TenantContextDto dto)
            {
                return dto;
            }

            return AsyncLocalContext.Value
                ?? throw new InvalidOperationException(
                    "Tenant context is not initialized. Ensure TenantContextMiddleware runs, or call SetTenantContext in background code.");
        }
    }

    public static void SetTenantContext(TenantContextDto context)
    {
        AsyncLocalContext.Value = context;
    }

    public static void ClearTenantContext()
    {
        AsyncLocalContext.Value = null;
    }
}
