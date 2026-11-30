// =============================================================================
// FILE    : CompanyNameLookup.cs
// LAYER   : Application -> MultiTenants -> Branding
// PURPOSE : Reads the current company's sign-in name (TenantEntity.DisplayName
//           in the CENTRAL database) for CompanyBrandingDto.CompanyName.
// WHY     : Branding lives in the tenant DB, the company name in the central
//           DB; every branding handler needs both (same lookup as
//           RegisterUserCommandHandler).
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;

namespace Application.MultiTenants.Branding;

internal static class CompanyNameLookup
{
    public static async Task<string> GetCurrentCompanyNameAsync(
        this ITenantRepository tenantRepository,
        ITenantContext tenantContext,
        CancellationToken cancellationToken)
    {
        TenantEntity tenant = await tenantRepository.GetByIdAsync(tenantContext.TenantId, cancellationToken)
            ?? throw new ForbiddenException("Your company workspace was not found.");

        return tenant.DisplayName;
    }
}
