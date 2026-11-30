// =============================================================================
// FILE    : ResetCompanyBrandingCommand.cs
// LAYER   : Application -> MultiTenants -> Branding -> ResetCompanyBranding
// PURPOSE : Returns the current company to the default branding (all settings
//           and the logo). Idempotent.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Branding.ResetCompanyBranding;

public sealed record ResetCompanyBrandingCommand : IRequest<CompanyBrandingDto>;
