// =============================================================================
// FILE    : CompanyBrandingDtoMapper.cs
// LAYER   : Application -> MultiTenants -> Branding
// PURPOSE : Single mapping from CompanyBrandingEntity (or "no row") to
//           CompanyBrandingDto. A missing row maps to the defaults of
//           CompanyBrandingEntity.CreateDefault() with IsCustomized = false.
// =============================================================================
using Domain.MultiTenants.Branding;

namespace Application.MultiTenants.Branding;

internal static class CompanyBrandingDtoMapper
{
    public static CompanyBrandingDto ToDto(this CompanyBrandingEntity? entity, string companyName) =>
        entity is null
            ? Map(CompanyBrandingEntity.CreateDefault(), companyName, isCustomized: false, updatedAt: null)
            : Map(entity, companyName, isCustomized: true, updatedAt: entity.UpdatedAt ?? entity.CreatedAt);

    public static CompanyBrandingDto ToDefaultDto(string companyName) => ToDto(null, companyName);

    private static CompanyBrandingDto Map(
        CompanyBrandingEntity entity,
        string companyName,
        bool isCustomized,
        DateTime? updatedAt) => new(
        companyName,
        entity.DisplayName,
        entity.Tagline,
        entity.WelcomeMessage,
        entity.PrimaryColor,
        entity.SidebarStyle,
        entity.CornerRadius,
        entity.FontFamily,
        entity.Density,
        entity.DefaultThemeMode,
        entity.SupportEmail,
        entity.SupportUrl,
        ToLogoDto(entity),
        isCustomized,
        updatedAt);

    private static CompanyLogoDto? ToLogoDto(CompanyBrandingEntity entity) =>
        entity is { LogoContent: { Length: > 0 } content, LogoContentType: { } contentType }
            ? new CompanyLogoDto($"data:{contentType};base64,{Convert.ToBase64String(content)}", contentType, content.Length)
            : null;
}
