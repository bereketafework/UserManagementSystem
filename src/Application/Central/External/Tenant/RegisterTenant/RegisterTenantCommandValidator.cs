// =============================================================================
// FILE    : RegisterTenantCommandValidator.cs
// LAYER   : Application -> Central -> External -> Tenant -> RegisterTenant
// PURPOSE : Input rules for tenant registration (runs before the handler via
//           ValidationBehavior): required/length rules, and the time zone and
//           locale must be ones .NET actually knows.
// =============================================================================
using System.Globalization;
using Domain.Central.External.Tenant;
using FluentValidation;

namespace Application.Central.External.Tenant.RegisterTenant;

public sealed class RegisterTenantCommandValidator : AbstractValidator<RegisterTenantCommand>
{
    public RegisterTenantCommandValidator()
    {
        RuleFor(x => x.DisplayName)
            .NotEmpty().WithMessage("Display name is required.")
            .MaximumLength(TenantEntity.DisplayNameMaxLength)
            .WithMessage($"Display name cannot exceed {TenantEntity.DisplayNameMaxLength} characters.");

        RuleFor(x => x.TimeZone)
            .MaximumLength(TenantEntity.TimeZoneMaxLength)
            .Must(BeKnownTimeZone).WithMessage("Time zone '{PropertyValue}' is not a known time zone id (e.g. 'UTC', 'Africa/Addis_Ababa').")
            .When(x => !string.IsNullOrWhiteSpace(x.TimeZone));

        RuleFor(x => x.DefaultLocale)
            .MaximumLength(TenantEntity.DefaultLocaleMaxLength)
            .Must(BeKnownCulture).WithMessage("Locale '{PropertyValue}' is not a known culture (e.g. 'en-US', 'am-ET').")
            .When(x => !string.IsNullOrWhiteSpace(x.DefaultLocale));
    }

    private static bool BeKnownTimeZone(string? timeZone) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(timeZone!.Trim(), out _);

    private static bool BeKnownCulture(string? locale) =>
        CultureInfo.GetCultures(CultureTypes.AllCultures)
            .Any(c => c.Name.Length > 0 && string.Equals(c.Name, locale!.Trim(), StringComparison.OrdinalIgnoreCase));
}
