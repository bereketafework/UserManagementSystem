// =============================================================================
// FILE    : AuthConstants.cs
// LAYER   : Application -> MultiTenants -> Auth
// PURPOSE : Shared authentication constants, messages and password rules.
// =============================================================================
using Domain.Central.Account;
using FluentValidation;

namespace Application.MultiTenants.Auth;

internal static class AuthConstants
{
    public const int OneTimePasswordExpiryHours = 24;

    // One message for unknown email, wrong password and an unusable company, so
    // sign-in cannot reveal which accounts or memberships exist.
    public const string InvalidCredentialsMessage = "Invalid email or password.";

    public const string NoWorkspaceAccessMessage = "You do not have access to this company workspace.";

    public static IRuleBuilderOptions<T, string> ValidStrongPassword<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder
            .NotEmpty().WithMessage("New password is required.")
            .MinimumLength(UserAccountEntity.PasswordMinLength)
            .WithMessage($"New password must be at least {UserAccountEntity.PasswordMinLength} characters long.")
            .MaximumLength(UserAccountEntity.PasswordMaxLength)
            .WithMessage($"New password cannot exceed {UserAccountEntity.PasswordMaxLength} characters.")
            .Must(HasUppercase).WithMessage("New password must contain at least one uppercase letter.")
            .Must(HasLowercase).WithMessage("New password must contain at least one lowercase letter.")
            .Must(HasDigit).WithMessage("New password must contain at least one digit.")
            .Must(HasSpecialCharacter).WithMessage("New password must contain at least one special character.");

    public static bool SameCompanyName(string left, string right) =>
        string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool HasUppercase(string password) =>
        !string.IsNullOrEmpty(password) && password.Any(char.IsUpper);

    private static bool HasLowercase(string password) =>
        !string.IsNullOrEmpty(password) && password.Any(char.IsLower);

    private static bool HasDigit(string password) =>
        !string.IsNullOrEmpty(password) && password.Any(char.IsDigit);

    private static bool HasSpecialCharacter(string password) =>
        !string.IsNullOrEmpty(password) && password.Any(c => !char.IsLetterOrDigit(c));
}
