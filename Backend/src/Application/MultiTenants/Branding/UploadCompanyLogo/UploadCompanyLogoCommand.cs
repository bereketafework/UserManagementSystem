// =============================================================================
// FILE    : UploadCompanyLogoCommand.cs
// LAYER   : Application -> MultiTenants -> Branding -> UploadCompanyLogo
// PURPOSE : Sets (or replaces) the current company's logo. The WebAPI reads
//           the uploaded multipart file into Content; ContentType is the
//           type the client declared (verified against the real bytes);
//           FileName is informational only - it never decides the type.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Branding.UploadCompanyLogo;

public sealed record UploadCompanyLogoCommand(
    byte[] Content,
    string? ContentType,
    string? FileName) : IRequest<CompanyBrandingDto>;
