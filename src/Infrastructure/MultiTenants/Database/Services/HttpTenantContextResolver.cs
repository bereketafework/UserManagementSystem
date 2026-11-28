// =============================================================================
// FILE    : HttpTenantContextResolver.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : Finds the tenant of the current HTTP request and validates it.
// ORDER   : 1. JWT claims  `tenant_id` / `sub_tenant_id`   (preferred)
//           2. Headers     `X-Tenant-Id` / `X-Sub-Tenant-Id` (fallback)
//           Then checks the tenant exists in the CENTRAL DB and is Active.
// WHY     : The validated TenantEntity is cached in HttpContext.Items so
//           TenantConnectionStringProvider does not query the central DB again
//           for the same request.
// ERRORS  : throws ForbiddenException (unknown / inactive / missing tenant)
//           -> 403 ProblemDetails via GlobalExceptionHandler.
// =============================================================================
using System.Security.Claims;
using Application.Abstractions.DTOs;
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Infrastructure.MultiTenants.Database.Services;

public sealed class HttpTenantContextResolver(
    IHttpContextAccessor httpContextAccessor,
    ITenantRepository tenantRepository) : ITenantContextResolver
{
    public const string TenantIdClaim = "tenant_id";
    public const string SubTenantIdClaim = "sub_tenant_id";
    public const string TenantIdHeader = "X-Tenant-Id";
    public const string SubTenantIdHeader = "X-Sub-Tenant-Id";

    public async Task<TenantContextDto> ResolveAsync(CancellationToken ct)
    {
        HttpContext httpContext = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("No HttpContext available.");

        (Guid tenantId, Guid? subTenantId) = ResolveTenantIdentifiers(httpContext);

        TenantEntity tenant = await tenantRepository.GetByIdAsync(tenantId, ct)
            ?? throw new ForbiddenException($"Tenant '{tenantId}' not found.");

        if (tenant.Status != TenantStatus.Active)
        {
            throw new ForbiddenException($"Tenant '{tenantId}' is inactive.");
        }

        httpContext.Items[typeof(TenantEntity)] = tenant;

        return new TenantContextDto
        {
            TenantId = tenant.TenantId,
            SubTenantId = subTenantId ?? Guid.Empty,
        };
    }

    private static (Guid TenantId, Guid? SubTenantId) ResolveTenantIdentifiers(HttpContext context)
    {
        // 1. JWT first
        if (context.User.Identity?.IsAuthenticated == true)
        {
            Claim? tenantClaim = context.User.FindFirst(TenantIdClaim);
            if (tenantClaim is not null)
            {
                Claim? subTenantClaim = context.User.FindFirst(SubTenantIdClaim);
                return (
                    ParseGuid(tenantClaim.Value, "JWT tenant_id"),
                    subTenantClaim is null ? null : ParseGuid(subTenantClaim.Value, "JWT sub_tenant_id"));
            }
        }

        // 2. Header fallback
        if (context.Request.Headers.TryGetValue(TenantIdHeader, out StringValues tenantHeader)
            && !StringValues.IsNullOrEmpty(tenantHeader))
        {
            Guid? subTenantId = null;
            if (context.Request.Headers.TryGetValue(SubTenantIdHeader, out StringValues subTenantHeader)
                && !StringValues.IsNullOrEmpty(subTenantHeader))
            {
                subTenantId = ParseGuid(subTenantHeader.ToString(), SubTenantIdHeader);
            }

            return (ParseGuid(tenantHeader.ToString(), TenantIdHeader), subTenantId);
        }

        throw new ForbiddenException("Tenant identification not provided. Provide JWT claims or tenant headers.");
    }

    private static Guid ParseGuid(string value, string source)
    {
        if (!Guid.TryParse(value, out Guid guid))
        {
            throw new ForbiddenException($"Invalid GUID in {source}.");
        }

        return guid;
    }
}
