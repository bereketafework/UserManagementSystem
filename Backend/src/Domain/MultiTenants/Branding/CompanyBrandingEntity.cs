// =============================================================================
// FILE    : CompanyBrandingEntity.cs
// LAYER   : Domain -> MultiTenants -> Branding
// PURPOSE : A company's look & feel, stored as AT MOST ONE row in the
//           company's own tenant database:
//             - texts      : DisplayName, Tagline, WelcomeMessage
//             - theme      : PrimaryColor (#rrggbb, stored lower-case),
//                            SidebarStyle, CornerRadius, FontFamily, Density,
//                            DefaultThemeMode
//             - support    : SupportEmail, SupportUrl (absolute http/https)
//             - logo       : LogoContent bytes + LogoContentType
//                            (rules in CompanyLogoRules)
// LIFECYCLE: no row = defaults (the company never customized anything). The
//           first save creates the row from CreateDefault() (the defaults
//           live in the constructor below); "reset" deletes it. The row always uses SingletonId as its key, so two concurrent
//           first saves fail on the primary key instead of creating duplicates.
// RULES   : texts are trimmed and blank -> null; every invariant is checked
//           here too (BadRequestException) even though validators run first.
// =============================================================================
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Domain.Common;
using Domain.Common.Exceptions;

namespace Domain.MultiTenants.Branding;

public sealed class CompanyBrandingEntity : BaseEntity
{
    public const int DisplayNameMaxLength = 100;
    public const int TaglineMaxLength = 160;
    public const int WelcomeMessageMaxLength = 500;
    public const int PrimaryColorLength = 7;
    public const int SupportEmailMaxLength = 256;
    public const int SupportUrlMaxLength = 500;

    public const string DefaultPrimaryColor = "#4f46e5";

    // Key of the one branding row every tenant database may hold.
    public static readonly Guid SingletonId = new("0193a9c4-7b2e-7c1d-9f00-b4a2d1e0c0de");

    // Used by EF Core when hydrating rows and by CreateDefault() (defaults = "never customized").
    private CompanyBrandingEntity()
    {
        Id = SingletonId;
        PrimaryColor = DefaultPrimaryColor;
        SidebarStyle = SidebarStyle.Default;
        CornerRadius = CornerRadius.Medium;
        FontFamily = BrandFontFamily.Inter;
        Density = UiDensity.Comfortable;
        DefaultThemeMode = ThemeMode.System;
    }

    public string? DisplayName { get; private set; }

    public string? Tagline { get; private set; }

    public string? WelcomeMessage { get; private set; }

    public string PrimaryColor { get; private set; }

    public SidebarStyle SidebarStyle { get; private set; }

    public CornerRadius CornerRadius { get; private set; }

    public BrandFontFamily FontFamily { get; private set; }

    public UiDensity Density { get; private set; }

    public ThemeMode DefaultThemeMode { get; private set; }

    public string? SupportEmail { get; private set; }

    public string? SupportUrl { get; private set; }

    public byte[]? LogoContent { get; private set; }

    public string? LogoContentType { get; private set; }

    public bool HasLogo => LogoContent is { Length: > 0 } && LogoContentType is not null;

    public static CompanyBrandingEntity CreateDefault() => new();

    // PUT semantics: every non-logo setting is replaced; a null / blank text clears it.
    public void UpdateSettings(CompanyBrandingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        // Validate everything first so a failure never leaves the entity half-updated.
        string? displayName = ValidateOptionalText(settings.DisplayName, nameof(DisplayName), DisplayNameMaxLength);
        string? tagline = ValidateOptionalText(settings.Tagline, nameof(Tagline), TaglineMaxLength);
        string? welcomeMessage = ValidateOptionalText(settings.WelcomeMessage, nameof(WelcomeMessage), WelcomeMessageMaxLength);
        string primaryColor = ValidatePrimaryColor(settings.PrimaryColor);
        SidebarStyle sidebarStyle = ValidateEnum(settings.SidebarStyle, nameof(SidebarStyle));
        CornerRadius cornerRadius = ValidateEnum(settings.CornerRadius, nameof(CornerRadius));
        BrandFontFamily fontFamily = ValidateEnum(settings.FontFamily, nameof(FontFamily));
        UiDensity density = ValidateEnum(settings.Density, nameof(Density));
        ThemeMode defaultThemeMode = ValidateEnum(settings.DefaultThemeMode, nameof(DefaultThemeMode));
        string? supportEmail = ValidateSupportEmail(settings.SupportEmail);
        string? supportUrl = ValidateSupportUrl(settings.SupportUrl);

        DisplayName = displayName;
        Tagline = tagline;
        WelcomeMessage = welcomeMessage;
        PrimaryColor = primaryColor;
        SidebarStyle = sidebarStyle;
        CornerRadius = cornerRadius;
        FontFamily = fontFamily;
        Density = density;
        DefaultThemeMode = defaultThemeMode;
        SupportEmail = supportEmail;
        SupportUrl = supportUrl;
    }

    public void SetLogo(byte[] content, string contentType)
    {
        ArgumentNullException.ThrowIfNull(content);

        string? error = CompanyLogoRules.GetValidationError(content, contentType);
        if (error is not null)
        {
            throw new BadRequestException(error);
        }

        // Copy so later changes to the caller's buffer cannot alter the stored logo.
        LogoContent = [.. content];
        LogoContentType = CompanyLogoRules.NormalizeContentType(contentType);
    }

    public void RemoveLogo()
    {
        LogoContent = null;
        LogoContentType = null;
    }

    // Trimmed text, or null when the value is null / empty / whitespace.
    public static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Trimmed, lower-case colour ("  #4F46E5 " -> "#4f46e5"), or null when blank.
    public static string? NormalizePrimaryColor(string? value)
    {
        string? trimmed = NormalizeOptionalText(value);
        return trimmed is null ? null : CultureInfo.InvariantCulture.TextInfo.ToLower(trimmed);
    }

    // Exactly "#rrggbb" with hexadecimal digits (either case).
    public static bool IsValidHexColor([NotNullWhen(true)] string? value) =>
        value is { Length: PrimaryColorLength }
        && value[0] == '#'
        && value.Skip(1).All(char.IsAsciiHexDigit);

    // Absolute http:// or https:// URL with a host.
    public static bool IsValidSupportUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && !string.IsNullOrEmpty(uri.Host);

    private static string? ValidateOptionalText(string? value, string fieldName, int maxLength)
    {
        string? normalized = NormalizeOptionalText(value);
        if (normalized is not null && normalized.Length > maxLength)
        {
            throw new BadRequestException($"{fieldName} cannot exceed {maxLength} characters.");
        }

        return normalized;
    }

    private static string ValidatePrimaryColor(string? value)
    {
        string? normalized = NormalizePrimaryColor(value);
        if (!IsValidHexColor(normalized))
        {
            throw new BadRequestException("PrimaryColor must be a hex color in the form #rrggbb.");
        }

        return normalized;
    }

    private static string? ValidateSupportEmail(string? value)
    {
        string? normalized = ValidateOptionalText(value, nameof(SupportEmail), SupportEmailMaxLength);
        if (normalized is not null && !normalized.Contains('@', StringComparison.Ordinal))
        {
            throw new BadRequestException("SupportEmail must be a valid email address.");
        }

        return normalized;
    }

    private static string? ValidateSupportUrl(string? value)
    {
        string? normalized = ValidateOptionalText(value, nameof(SupportUrl), SupportUrlMaxLength);
        if (normalized is not null && !IsValidSupportUrl(normalized))
        {
            throw new BadRequestException("SupportUrl must be an absolute http or https URL.");
        }

        return normalized;
    }

    private static TEnum ValidateEnum<TEnum>(TEnum value, string fieldName)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new BadRequestException($"Invalid {fieldName} '{value}'.");
        }

        return value;
    }
}
