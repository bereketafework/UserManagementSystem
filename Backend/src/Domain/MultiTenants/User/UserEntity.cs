// =============================================================================
// FILE    : UserEntity.cs
// LAYER   : Domain -> MultiTenants -> User
// PURPOSE : User aggregate stored inside each company's own tenant database.
//           Supports initial One-Time Password (OTP) onboarding, mandatory
//           first-time password setup, and ongoing role/status management.
// =============================================================================
using System.Globalization;
using Domain.Common;
using Domain.Common.Exceptions;

namespace Domain.MultiTenants.User;

public sealed class UserEntity : BaseEntity
{
    public const int EmailMaxLength = 256;
    public const int FullNameMaxLength = 200;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
    public const int PasswordHashMaxLength = 512;

    public string Email { get; private set; }

    public string FullName { get; private set; }

    public UserRole Role { get; private set; }

    public string? PasswordHash { get; private set; }

    public string? OneTimePasswordHash { get; private set; }

    public DateTime? OneTimePasswordExpiresAt { get; private set; }

    public bool MustChangePassword { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public DateTime? PasswordChangedAt { get; private set; }

    // Used by EF Core when hydrating rows from the database.
    private UserEntity()
    {
        Email = string.Empty;
        FullName = string.Empty;
    }

    private UserEntity(
        string email,
        string fullName,
        UserRole role,
        string oneTimePasswordHash,
        DateTime oneTimePasswordExpiresAt)
    {
        Email = email;
        FullName = fullName;
        Role = role;
        OneTimePasswordHash = oneTimePasswordHash;
        OneTimePasswordExpiresAt = ToUtc(oneTimePasswordExpiresAt);
        MustChangePassword = true;
        IsActive = true;
    }

    public static UserEntity Create(
        string email,
        string fullName,
        UserRole role,
        string oneTimePasswordHash,
        DateTime oneTimePasswordExpiresAt)
    {
        string normalizedEmail = NormalizeAndValidateEmail(email);
        string normalizedName = ValidateRequiredText(fullName, nameof(FullName), FullNameMaxLength);
        ValidateRole(role);
        string validatedOtpHash = ValidateRequiredText(oneTimePasswordHash, nameof(OneTimePasswordHash), PasswordHashMaxLength);

        return new UserEntity(normalizedEmail, normalizedName, role, validatedOtpHash, oneTimePasswordExpiresAt);
    }

    public void Update(string? fullName, UserRole? role, bool? isActive)
    {
        if (fullName is not null)
        {
            FullName = ValidateRequiredText(fullName, nameof(FullName), FullNameMaxLength);
        }

        if (role.HasValue)
        {
            ValidateRole(role.Value);
            Role = role.Value;
        }

        if (isActive.HasValue)
        {
            IsActive = isActive.Value;
        }
    }

    public void IssueOneTimePassword(string oneTimePasswordHash, DateTime expiresAt)
    {
        EnsureActive();
        PasswordHash = null;
        OneTimePasswordHash = ValidateRequiredText(oneTimePasswordHash, nameof(OneTimePasswordHash), PasswordHashMaxLength);
        OneTimePasswordExpiresAt = ToUtc(expiresAt);
        MustChangePassword = true;
    }

    public void CompletePasswordSetupWithOtp(string newPasswordHash, DateTime utcNow)
    {
        if (!MustChangePassword)
        {
            throw new BadRequestException("One-time password setup has already been completed.");
        }

        SetPassword(newPasswordHash, utcNow);
    }

    public void ChangePassword(string newPasswordHash, DateTime utcNow)
    {
        if (MustChangePassword)
        {
            throw new BadRequestException("Complete one-time password setup before performing a standard password change.");
        }

        SetPassword(newPasswordHash, utcNow);
    }

    public void RecordLogin(DateTime utcNow)
    {
        EnsureActive();
        LastLoginAt = ToUtc(utcNow);
    }

    public bool IsOneTimePasswordExpired(DateTime utcNow) =>
        OneTimePasswordExpiresAt is null || OneTimePasswordExpiresAt.Value <= ToUtc(utcNow);

    public void EnsureActive()
    {
        if (!IsActive)
        {
            throw new ForbiddenException("User account is inactive.");
        }
    }

    public static string NormalizeEmail(string email)
    {
        string trimmed = ValidateRequiredText(email, nameof(Email), EmailMaxLength);
        return CultureInfo.InvariantCulture.TextInfo.ToLower(trimmed);
    }

    private void SetPassword(string newPasswordHash, DateTime utcNow)
    {
        EnsureActive();
        PasswordHash = ValidateRequiredText(newPasswordHash, nameof(PasswordHash), PasswordHashMaxLength);
        OneTimePasswordHash = null;
        OneTimePasswordExpiresAt = null;
        MustChangePassword = false;
        PasswordChangedAt = ToUtc(utcNow);
    }

    private static string NormalizeAndValidateEmail(string email)
    {
        string normalized = NormalizeEmail(email);
        if (!normalized.Contains('@', StringComparison.Ordinal))
        {
            throw new BadRequestException("Email must be a valid email address.");
        }

        return normalized;
    }

    private static string ValidateRequiredText(string value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BadRequestException($"{fieldName} is required.");
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new BadRequestException($"{fieldName} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }

    private static void ValidateRole(UserRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new BadRequestException($"Invalid user role '{role}'.");
        }
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
