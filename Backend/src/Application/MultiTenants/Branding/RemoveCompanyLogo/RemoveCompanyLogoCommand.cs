// =============================================================================
// FILE    : RemoveCompanyLogoCommand.cs
// LAYER   : Application -> MultiTenants -> Branding -> RemoveCompanyLogo
// PURPOSE : Removes the current company's logo and keeps every other branding
//           setting. Idempotent: removing a missing logo is not an error.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Branding.RemoveCompanyLogo;

public sealed record RemoveCompanyLogoCommand : IRequest<CompanyBrandingDto>;
