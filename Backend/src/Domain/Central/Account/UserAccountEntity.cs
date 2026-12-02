// =============================================================================
// FILE    : UserAccountEntity.cs
// LAYER   : Domain -> Central -> Account
// PURPOSE : The GLOBAL identity of a person, stored once in the CENTRAL database:
//           one email, one password, whatever number of companies.
//           What the person may do inside a company lives in that company's
//           own database (UserEntity + roles), linked by the same id.
// ONBOARDING: a new account starts with a one-time password and must choose a
//           permanent password before it can enter any company.
// SECURITY: Once a password is chosen, no company administrator can reset it -
//           the account may belong to other companies too.
// =============================================================================
using Domain.Common;
using Domain.Common.Exceptions;

namespace Domain.Central.Account;

public sealed class UserAccountEntity : BaseEntity
{
    public const int EmailMaxLength = 256;
    public const int FullNameMaxLength = 200;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
    public const int PasswordHashMaxLength = 512;

    // Used by EF Core when hydrating rows from the database.
    private UserAccountEntity()
    {
        Email = string.Empty;
        FullName = string.Empty;
    }

    private UserAccountEntity(string email, string fullName, string oneTimePasswordHash, DateTime oneTimePasswordExpiresAt)
    {
        Email = email;
        FullName = fullName;
        OneTimePasswordHash = oneTimePasswordHash;
        OneTimePasswordExpiresAt = DomainGuard.ToUtc(oneTimePasswordExpiresAt);
        MustChangePassword = true;
        IsActive = true;
    }

    public string Email { get; private set; }

    public string FullName { get; private set; }

    public string? PasswordHash { get; private set; }

    public string? OneTimePasswordHash { get; private set; }

    public DateTime? OneTimePasswordExpiresAt { get; private set; }

    public bool MustChangePassword { get; private set; }

    // Global switch (platform level). Per-company access is UserEntity.IsActive.
    public bool IsActive { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public DateTime? PasswordChangedAt { get; private set; }

    public static UserAccountEntity Create(
        string email,
        string fullName,
        string oneTimePasswordHash,
        DateTime oneTimePasswordExpiresAt)
    {
        return new UserAccountEntity(
            NormalizeEmail(email),
            DomainGuard.RequiredText(fullName, nameof(FullName), FullNameMaxLength),
            DomainGuard.RequiredText(oneTimePasswordHash, nameof(OneTimePasswordHash), PasswordHashMaxLength),
            oneTimePasswordExpiresAt);
    }

    public static string NormalizeEmail(string email) => DomainGuard.Email(email, EmailMaxLength);

    // A new one-time password is only allowed while the account has never chosen
    // a password; afterwards it would let one company take over a shared account.
    public void ReissueOneTimePassword(string oneTimePasswordHash, DateTime expiresAt)
    {
        EnsureActive();
        if (!MustChangePassword)
        {
            throw new BadRequestException(
                $"{Email} has already chosen a password. They can sign in with it; a new one-time password is not needed.");
        }

        OneTimePasswordHash = DomainGuard.RequiredText(oneTimePasswordHash, nameof(OneTimePasswordHash), PasswordHashMaxLength);
        OneTimePasswordExpiresAt = DomainGuard.ToUtc(expiresAt);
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
        LastLoginAt = DomainGuard.ToUtc(utcNow);
    }

    public bool IsOneTimePasswordExpired(DateTime utcNow) =>
        OneTimePasswordExpiresAt is null || OneTimePasswordExpiresAt.Value <= DomainGuard.ToUtc(utcNow);

    public void EnsureActive()
    {
        if (!IsActive)
        {
            throw new ForbiddenException("Your account is disabled.");
        }
    }

    private void SetPassword(string newPasswordHash, DateTime utcNow)
    {
        EnsureActive();
        PasswordHash = DomainGuard.RequiredText(newPasswordHash, nameof(PasswordHash), PasswordHashMaxLength);
        OneTimePasswordHash = null;
        OneTimePasswordExpiresAt = null;
        MustChangePassword = false;
        PasswordChangedAt = DomainGuard.ToUtc(utcNow);
    }
}
