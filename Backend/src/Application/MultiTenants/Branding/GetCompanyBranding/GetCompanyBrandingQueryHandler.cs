// =============================================================================
// FILE    : GetCompanyBrandingQueryHandler.cs
// LAYER   : Application -> MultiTenants -> Branding -> GetCompanyBranding
// PURPOSE : Loads the branding row of the current tenant DB (if any) and the
//           company name from the central DB, and maps them to the DTO.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.MultiTenants.Branding;
using MediatR;

namespace Application.MultiTenants.Branding.GetCompanyBranding;

public sealed class GetCompanyBrandingQueryHandler(
    ICompanyBrandingRepository brandingRepository,
    ITenantRepository tenantRepository,
    ITenantContext tenantContext) : IRequestHandler<GetCompanyBrandingQuery, CompanyBrandingDto>
{
    public async Task<CompanyBrandingDto> Handle(GetCompanyBrandingQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string companyName = await tenantRepository.GetCurrentCompanyNameAsync(tenantContext, cancellationToken);
        CompanyBrandingEntity? branding = await brandingRepository.GetAsync(cancellationToken);

        return branding.ToDto(companyName);
    }
}
