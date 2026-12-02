// =============================================================================
// FILE    : LoginCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Auth -> Login
// PURPOSE : Validates sign-in input (company name is optional).
// =============================================================================
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using FluentValidation;

namespace Application.MultiTenants.Auth.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(UserAccountEntity.EmailMaxLength)
            .EmailAddress().WithMessage("Email must be a valid email address.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MaximumLength(UserAccountEntity.PasswordMaxLength);

        RuleFor(x => x.CompanyName)
            .MaximumLength(TenantEntity.DisplayNameMaxLength)
            .WithMessage($"Company name cannot exceed {TenantEntity.DisplayNameMaxLength} characters.");
    }
}
