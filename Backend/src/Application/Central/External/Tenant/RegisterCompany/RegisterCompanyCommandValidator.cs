// =============================================================================
// FILE    : RegisterCompanyCommandValidator.cs
// LAYER   : Application -> Central -> External -> Tenant -> RegisterCompany
// PURPOSE : Validates public company registration inputs.
// =============================================================================
using Domain.Central.External.Tenant;
using Domain.Common.Access;
using Domain.MultiTenants.User;
using FluentValidation;

namespace Application.Central.External.Tenant.RegisterCompany;

public sealed class RegisterCompanyCommandValidator : AbstractValidator<RegisterCompanyCommand>
{
    public RegisterCompanyCommandValidator()
    {
        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Company name is required.")
            .MaximumLength(TenantEntity.DisplayNameMaxLength)
            .WithMessage($"Company name cannot exceed {TenantEntity.DisplayNameMaxLength} characters.")
            .Must(TenantValidationRules.ContainAsciiAlphanumeric)
            .WithMessage("Company name must contain at least one letter or digit.");

        RuleFor(x => x.CompanyEmail)
            .NotEmpty().WithMessage("Company email is required.")
            .MaximumLength(TenantEntity.CompanyEmailMaxLength)
            .WithMessage($"Company email cannot exceed {TenantEntity.CompanyEmailMaxLength} characters.")
            .EmailAddress().WithMessage("Company email must be a valid email address.");

        RuleFor(x => x.AdminFullName)
            .MaximumLength(UserEntity.FullNameMaxLength)
            .WithMessage($"Admin full name cannot exceed {UserEntity.FullNameMaxLength} characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.AdminFullName));

        RuleFor(x => x.DefaultLocale)
            .MaximumLength(TenantEntity.DefaultLocaleMaxLength)
            .Must(TenantValidationRules.BeKnownCulture)
            .WithMessage("Locale '{PropertyValue}' is not a known culture (e.g. 'en-US', 'am-ET').")
            .When(x => !string.IsNullOrWhiteSpace(x.DefaultLocale));

        RuleForEach(x => x.Products)
            .Must(ProductCatalog.IsSubscribable)
            .WithMessage((_, code) =>
                $"'{code}' is not a product a company can subscribe to. " +
                $"Use one of: {string.Join(", ", ProductCatalog.Subscribable.Select(p => p.Code))}.");
    }
}
