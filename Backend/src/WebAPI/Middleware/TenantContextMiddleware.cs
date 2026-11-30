// =============================================================================
// FILE    : TenantContextMiddleware.cs
// LAYER   : WebAPI -> Middleware
// PURPOSE : Resolves the tenant ONCE per protected tenant request from the
//           caller's JWT `tenant_id` claim.
// SKIPS   : central endpoints, health, swagger/openapi, unmatched routes (404)
//           and endpoints marked [SkipTenantResolution] - the public sign-in
//           endpoints resolve the tenant from the company name instead.
// =============================================================================
using Application.Abstractions.Interfaces;
using WebAPI.Attributes;
using WebAPI.Central.Controllers;

namespace WebAPI.Middleware;

public sealed class TenantContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ITenantContextResolver tenantContextResolver)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(tenantContextResolver);

        if (!IsNonTenantEndpoint(context))
        {
            // Stores the tenant in HttpContext.Items for ITenantContext.
            await tenantContextResolver.ResolveAsync(context.RequestAborted);
        }

        await next(context);
    }

    private static bool IsNonTenantEndpoint(HttpContext context)
    {
        Endpoint? endpoint = context.GetEndpoint();
        if (endpoint is null || endpoint.Metadata.GetMetadata<SkipTenantResolutionAttribute>() is not null)
        {
            return true;
        }

        string path = context.Request.Path.Value ?? string.Empty;
        if (string.IsNullOrWhiteSpace(path) || path == "/")
        {
            return true;
        }

        return path.Contains(CentralApiRoutes.ServicePrefix, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/health", StringComparison.OrdinalIgnoreCase)
            || path.Contains("swagger", StringComparison.OrdinalIgnoreCase)
            || path.Contains("openapi", StringComparison.OrdinalIgnoreCase);
    }
}
