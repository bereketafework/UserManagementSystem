// =============================================================================
// FILE    : CompanyBrandingSettings.cs
// LAYER   : Domain -> MultiTenants -> Branding
// PURPOSE : Every editable, non-logo branding setting in one value object.
//           CompanyBrandingEntity.UpdateSettings(...) replaces all of them at
//           once (PUT semantics: a null text clears it).
// WHY     : One parameter instead of eleven keeps the entity API readable and
//           lets the handler map a command in a single expression.
// =============================================================================
namespace Domain.MultiTenants.Branding;

public sealed record CompanyBrandingSettings(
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
    string? SupportUrl);
