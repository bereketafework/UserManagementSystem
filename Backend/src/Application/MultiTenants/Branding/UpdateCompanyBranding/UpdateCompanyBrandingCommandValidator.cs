// =============================================================================
// FILE    : UpdateCompanyBrandingCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Branding -> UpdateCompanyBranding
// PURPOSE : Validates branding settings. Texts are checked AFTER the same
//           normalisation the entity applies (trimmed, blank -> null), so
//           "  Acme  " counts as 4 characters and "   " is simply cleared.
//           Errors are keyed by the command property name (PascalCase) -
//           OverridePropertyName keeps that key for the normalised rules.
// =============================================================================
using Domain.MultiTenants.Branding;
using FluentValidation;

namespace Application.MultiTenants.Branding.UpdateCompanyBranding;

public sealed class UpdateCompanyBrandingCommandValidator : AbstractValidator<UpdateCompanyBrandingCommand>
{
    public UpdateCompanyBrandingCommandValidator()
    {
        RuleFor(x => CompanyBrandingEntity.NormalizeOptionalText(x.DisplayName))
            .MaximumLength(CompanyBrandingEntity.DisplayNameMaxLength)
            .WithMessage($"Display name cannot exceed {CompanyBrandingEntity.DisplayNameMaxLength} characters.")
            .OverridePropertyName(nameof(UpdateCompanyBrandingCommand.DisplayName));

        RuleFor(x => CompanyBrandingEntity.NormalizeOptionalText(x.Tagline))
            .MaximumLength(CompanyBrandingEntity.TaglineMaxLength)
            .WithMessage($"Tagline cannot exceed {CompanyBrandingEntity.TaglineMaxLength} characters.")
            .OverridePropertyName(nameof(UpdateCompanyBrandingCommand.Tagline));

        RuleFor(x => CompanyBrandingEntity.NormalizeOptionalText(x.WelcomeMessage))
            .MaximumLength(CompanyBrandingEntity.WelcomeMessageMaxLength)
            .WithMessage($"Welcome message cannot exceed {CompanyBrandingEntity.WelcomeMessageMaxLength} characters.")
            .OverridePropertyName(nameof(UpdateCompanyBrandingCommand.WelcomeMessage));

        RuleFor(x => CompanyBrandingEntity.NormalizePrimaryColor(x.PrimaryColor))
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Primary color is required.")
            .Must(CompanyBrandingEntity.IsValidHexColor)
            .WithMessage("Primary color must be a hex color in the form #rrggbb (for example #4f46e5).")
            .OverridePropertyName(nameof(UpdateCompanyBrandingCommand.PrimaryColor));

        RuleFor(x => x.SidebarStyle)
            .IsInEnum().WithMessage("Sidebar style must be Default, Tinted or Brand.");

        RuleFor(x => x.CornerRadius)
            .IsInEnum().WithMessage("Corner radius must be Sharp, Small, Medium or Large.");

        RuleFor(x => x.FontFamily)
            .IsInEnum().WithMessage("Font family must be Inter, System, Serif or Rounded.");

        RuleFor(x => x.Density)
            .IsInEnum().WithMessage("Density must be Comfortable or Compact.");

        RuleFor(x => x.DefaultThemeMode)
            .IsInEnum().WithMessage("Default theme mode must be System, Light or Dark.");

        RuleFor(x => CompanyBrandingEntity.NormalizeOptionalText(x.SupportEmail))
            .Cascade(CascadeMode.Stop)
            .MaximumLength(CompanyBrandingEntity.SupportEmailMaxLength)
            .WithMessage($"Support email cannot exceed {CompanyBrandingEntity.SupportEmailMaxLength} characters.")
            .EmailAddress().WithMessage("Support email must be a valid email address.")
            .OverridePropertyName(nameof(UpdateCompanyBrandingCommand.SupportEmail));

        RuleFor(x => CompanyBrandingEntity.NormalizeOptionalText(x.SupportUrl))
            .Cascade(CascadeMode.Stop)
            .MaximumLength(CompanyBrandingEntity.SupportUrlMaxLength)
            .WithMessage($"Support URL cannot exceed {CompanyBrandingEntity.SupportUrlMaxLength} characters.")
            .Must(url => url is null || CompanyBrandingEntity.IsValidSupportUrl(url))
            .WithMessage("Support URL must be an absolute http:// or https:// URL.")
            .OverridePropertyName(nameof(UpdateCompanyBrandingCommand.SupportUrl));
    }
}
