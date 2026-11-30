// =============================================================================
// FILE    : GetCompanyBrandingQuery.cs
// LAYER   : Application -> MultiTenants -> Branding -> GetCompanyBranding
// PURPOSE : Reads the current company's branding (defaults when it was never
//           customized - nothing is created by reading).
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Branding.GetCompanyBranding;

public sealed record GetCompanyBrandingQuery : IRequest<CompanyBrandingDto>;
