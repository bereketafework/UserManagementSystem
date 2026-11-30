// =============================================================================
// FILE    : AuthConstants.cs
// LAYER   : Application -> MultiTenants -> Auth
// PURPOSE : Shared authentication constants and password validation rules.
// =============================================================================
using Domain.MultiTenants.User;
using FluentValidation;

namespace Application.MultiTenants.Auth;

internal static class AuthConstants
{
    public const int OneTimePasswordExpiryHours = 24;

    public static IRuleBuilderOptions<T, string> ValidStrongPassword<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder
            .NotEmpty().WithMessage("New password is required.")
            .MinimumLength(UserEntity.PasswordMinLength)
            .WithMessage($"New password must be at least {UserEntity.PasswordMinLength} characters long.")
            .MaximumLength(UserEntity.PasswordMaxLength)
            .WithMessage($"New password cannot exceed {UserEntity.PasswordMaxLength} characters.")
            .Must(HasUppercase).WithMessage("New password must contain at least one uppercase letter.")
            .Must(HasLowercase).WithMessage("New password must contain at least one lowercase letter.")
            .Must(HasDigit).WithMessage("New password must contain at least one digit.")
            .Must(HasSpecialCharacter).WithMessage("New password must contain at least one special character.");

    private static bool HasUppercase(string password) =>
        !string.IsNullOrEmpty(password) && password.Any(char.IsUpper);

    private static bool HasLowercase(string password) =>
        !string.IsNullOrEmpty(password) && password.Any(char.IsLower);

    private static bool HasDigit(string password) =>
        !string.IsNullOrEmpty(password) && password.Any(char.IsDigit);

    private static bool HasSpecialCharacter(string password) =>
        !string.IsNullOrEmpty(password) && password.Any(c => !char.IsLetterOrDigit(c));
}
