// =============================================================================
// FILE    : TenantContextMiddleware.cs
// LAYER   : WebAPI -> Middleware
// PURPOSE : For every TENANT request, resolves the tenant ONCE (via
//           ITenantContextResolver) and stores it in HttpContext.Items so the
//           rest of the request (handlers, repositories, DbContext factory)
//           knows which tenant database to use.
// SKIPPED : central routes, /public/, /health, swagger, openapi.
// WHY     : Centralises tenant resolution - controllers and handlers never
//           parse headers or claims themselves.
// ORDER   : must run AFTER UseAuthentication (it reads JWT claims).
// =============================================================================
using Application.Abstractions.DTOs;
using Application.Abstractions.Interfaces;
using WebAPI.Central.Controllers;

namespace WebAPI.Middleware;

public sealed class TenantContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ITenantContextResolver tenantContextResolver)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(tenantContextResolver);

        string path = context.Request.Path.Value ?? string.Empty;

        if (!IsCentralOrPublicEndpoint(path))
        {
            TenantContextDto tenantContext = await tenantContextResolver.ResolveAsync(context.RequestAborted);
            context.Items[nameof(TenantContextDto)] = tenantContext;
        }

        await next(context);
    }

    private static bool IsCentralOrPublicEndpoint(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path == "/")
        {
            return true;
        }

        return path.Contains(CentralApiRoutes.ServicePrefix, StringComparison.OrdinalIgnoreCase)
            || path.Contains("/public/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/health", StringComparison.OrdinalIgnoreCase)
            || path.Contains("swagger", StringComparison.OrdinalIgnoreCase)
            || path.Contains("openapi", StringComparison.OrdinalIgnoreCase);
    }
}
