// =============================================================================
// FILE    : HttpTenantContextResolver.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : Resolves the current request's tenant. Clients never send a tenant
//           id - the tenant comes from:
//             - the authenticated caller's JWT `tenant_id` claim (protected
//               endpoints, via TenantContextMiddleware), or
//             - the company name of a sign-in request (public auth endpoints,
//               the handler looks the company up and calls ActivateTenant).
//           Inactive tenants are rejected.
// =============================================================================
using System.Security.Claims;
using Application.Abstractions.DTOs;
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.MultiTenants.Database.Services;

public sealed class HttpTenantContextResolver(
    IHttpContextAccessor httpContextAccessor,
    ITenantRepository tenantRepository) : ITenantContextResolver
{
    public const string TenantIdClaim = "tenant_id";

    public async Task<TenantContextDto> ResolveAsync(CancellationToken ct)
    {
        HttpContext httpContext = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("No HttpContext available.");

        Guid tenantId = ResolveTenantIdFromClaims(httpContext.User);

        TenantEntity tenant = await tenantRepository.GetByIdAsync(tenantId, ct)
            ?? throw new ForbiddenException("Your company workspace was not found.");

        if (tenant.Status != TenantStatus.Active)
        {
            throw new ForbiddenException("Your company workspace is inactive.");
        }

        return Store(httpContext, tenant);
    }

    public void ActivateTenant(TenantEntity tenant)
    {
        ArgumentNullException.ThrowIfNull(tenant);

        HttpContext httpContext = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("No HttpContext available.");

        Store(httpContext, tenant);
    }

    private static TenantContextDto Store(HttpContext httpContext, TenantEntity tenant)
    {
        var context = new TenantContextDto { TenantId = tenant.TenantId };

        // Read by TenantContextAccessor (ITenantContext) and TenantConnectionStringProvider.
        httpContext.Items[typeof(TenantEntity)] = tenant;
        httpContext.Items[nameof(TenantContextDto)] = context;
        return context;
    }

    private static Guid ResolveTenantIdFromClaims(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedException("Sign in to access your company workspace.");
        }

        string? value = user.FindFirst(TenantIdClaim)?.Value;
        if (!Guid.TryParse(value, out Guid tenantId) || tenantId == Guid.Empty)
        {
            throw new ForbiddenException("Your access token is not linked to a company workspace.");
        }

        return tenantId;
    }
}
