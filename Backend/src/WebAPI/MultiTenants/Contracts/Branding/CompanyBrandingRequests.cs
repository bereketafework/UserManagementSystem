// =============================================================================
// FILE    : CompanyBrandingRequests.cs
// LAYER   : WebAPI -> MultiTenants -> Contracts -> Branding
// PURPOSE : HTTP request contract for PUT .../company/branding (full replace of
//           every non-logo setting; enums travel as strings). An omitted field
//           takes its default (texts -> null, enums -> the default option);
//           only primaryColor is required. The logo is uploaded separately as
//           multipart/form-data field "file".
// =============================================================================
using Domain.MultiTenants.Branding;

namespace WebAPI.MultiTenants.Contracts.Branding;

public sealed class UpdateCompanyBrandingRequest
{
    public string? DisplayName { get; init; }

    public string? Tagline { get; init; }

    public string? WelcomeMessage { get; init; }

    // Required, "#rrggbb" (any case; stored lower-case).
    public string? PrimaryColor { get; init; }

    public SidebarStyle SidebarStyle { get; init; } = SidebarStyle.Default;

    public CornerRadius CornerRadius { get; init; } = CornerRadius.Medium;

    public BrandFontFamily FontFamily { get; init; } = BrandFontFamily.Inter;

    public UiDensity Density { get; init; } = UiDensity.Comfortable;

    public ThemeMode DefaultThemeMode { get; init; } = ThemeMode.System;

    public string? SupportEmail { get; init; }

    public string? SupportUrl { get; init; }
}
