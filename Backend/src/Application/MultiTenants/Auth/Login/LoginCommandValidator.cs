// =============================================================================
// FILE    : LoginCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Auth -> Login
// PURPOSE : Validates tenant user login input.
// =============================================================================
using Domain.Central.External.Tenant;
using Domain.MultiTenants.User;
using FluentValidation;

namespace Application.MultiTenants.Auth.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Company name is required.")
            .MaximumLength(TenantEntity.DisplayNameMaxLength)
            .WithMessage($"Company name cannot exceed {TenantEntity.DisplayNameMaxLength} characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(UserEntity.EmailMaxLength)
            .EmailAddress().WithMessage("Email must be a valid email address.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MaximumLength(UserEntity.PasswordMaxLength);
    }
}
