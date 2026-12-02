// =============================================================================
// FILE    : ChangePasswordCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Auth -> ChangePassword
// PURPOSE : Validates change-password input and the strong-password rules.
// =============================================================================
using Domain.Central.Account;
using FluentValidation;

namespace Application.MultiTenants.Auth.ChangePassword;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(UserAccountEntity.EmailMaxLength)
            .EmailAddress().WithMessage("Email must be a valid email address.");

        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current or one-time password is required.")
            .MaximumLength(UserAccountEntity.PasswordMaxLength);

        RuleFor(x => x.NewPassword)
            .ValidStrongPassword()
            .NotEqual(x => x.CurrentPassword)
            .WithMessage("New password must be different from the current or one-time password.");
    }
}
