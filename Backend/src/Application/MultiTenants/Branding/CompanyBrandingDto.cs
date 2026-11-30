// =============================================================================
// FILE    : CompanyBrandingDto.cs
// LAYER   : Application -> MultiTenants -> Branding
// PURPOSE : Public response of every /company/branding endpoint.
//             CompanyName   - the company's sign-in name (TenantEntity
//                             DisplayName); read-only here
//             DisplayName.. - the branding settings (defaults when the
//                             company never customized them)
//             Logo          - null, or the image as a data: URL
//             IsCustomized  - false when the company has no saved branding
//             UpdatedAt     - last save (UTC), null when not customized
// =============================================================================
using Domain.MultiTenants.Branding;

namespace Application.MultiTenants.Branding;

public sealed record CompanyBrandingDto(
    string CompanyName,
    string? DisplayName,
    string? Tagline,
    string? WelcomeMessage,
    string PrimaryColor,
    SidebarStyle SidebarStyle,
    CornerRadius CornerRadius,
    BrandFontFamily FontFamily,
    UiDensity Density,
    ThemeMode DefaultThemeMode,
    string? SupportEmail,
    string? SupportUrl,
    CompanyLogoDto? Logo,
    bool IsCustomized,
    DateTime? UpdatedAt);

// DataUrl = "data:{ContentType};base64,{bytes}" - usable directly as an <img src>.
public sealed record CompanyLogoDto(
    string DataUrl,
    string ContentType,
    int SizeBytes);
