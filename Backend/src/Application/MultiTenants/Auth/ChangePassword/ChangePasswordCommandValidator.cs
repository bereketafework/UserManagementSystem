// =============================================================================
// FILE    : ChangePasswordCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Auth -> ChangePassword
// PURPOSE : Validates password-change inputs and enforces password complexity.
// =============================================================================
using Domain.Central.External.Tenant;
using Domain.MultiTenants.User;
using FluentValidation;

namespace Application.MultiTenants.Auth.ChangePassword;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Company name is required.")
            .MaximumLength(TenantEntity.DisplayNameMaxLength)
            .WithMessage($"Company name cannot exceed {TenantEntity.DisplayNameMaxLength} characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(UserEntity.EmailMaxLength)
            .EmailAddress().WithMessage("Email must be a valid email address.");

        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current or one-time password is required.")
            .MaximumLength(UserEntity.PasswordMaxLength);

        RuleFor(x => x.NewPassword)
            .ValidStrongPassword()
            .NotEqual(x => x.CurrentPassword)
            .WithMessage("New password must be different from the current or one-time password.");
    }
}
