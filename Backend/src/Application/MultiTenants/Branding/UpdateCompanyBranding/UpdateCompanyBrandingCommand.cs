// =============================================================================
// FILE    : UpdateCompanyBrandingCommand.cs
// LAYER   : Application -> MultiTenants -> Branding -> UpdateCompanyBranding
// PURPOSE : Replaces ALL non-logo branding settings of the current company
//           (PUT semantics: a null / blank text clears it). Creates the
//           branding row on the first save; the logo is left untouched.
// =============================================================================
using Domain.MultiTenants.Branding;
using MediatR;

namespace Application.MultiTenants.Branding.UpdateCompanyBranding;

public sealed record UpdateCompanyBrandingCommand(
    string? DisplayName,
    string? Tagline,
    string? WelcomeMessage,
    string? PrimaryColor,
    SidebarStyle SidebarStyle,
    CornerRadius CornerRadius,
    BrandFontFamily FontFamily,
    UiDensity Density,
    ThemeMode DefaultThemeMode,
    string? SupportEmail,
    string? SupportUrl) : IRequest<CompanyBrandingDto>;
