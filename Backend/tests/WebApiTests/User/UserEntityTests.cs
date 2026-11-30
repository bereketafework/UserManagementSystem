// =============================================================================
// FILE    : UserEntityTests.cs
// LAYER   : tests -> WebApiTests -> User   (pure unit tests, no database)
// PURPOSE : Verifies UserEntity domain invariants, OTP password lifecycle,
//           password hashing, and TenantDatabaseNameBuilder formatting rules.
// =============================================================================
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using Infrastructure.MultiTenants.Database.Services;
using Infrastructure.Security;
using Shouldly;

namespace WebApiTests.User;

public sealed class UserEntityTests
{
    [Theory]
    [InlineData("Acme Trading", "AcmeTradingDb")]
    [InlineData("bereket tech", "BereketTechDb")]
    [InlineData("Acme-Trading & Co.", "AcmeTradingCoDb")]
    [InlineData("3M Corp", "Company3MCorpDb")]
    [InlineData("Café Tech", "CafeTechDb")]
    public void TenantDatabaseNameBuilder_FormatsCompanyNameWithDbSuffix(string companyName, string expected)
    {
        string result = TenantDatabaseNameBuilder.Build(companyName);
        result.ShouldBe(expected);
    }

    [Fact]
    public void TenantDatabaseNameBuilder_TruncatesLongNamesToPostgreSqlLimit()
    {
        string longName = new('A', 100);
        string result = TenantDatabaseNameBuilder.Build(longName);

        result.Length.ShouldBe(63);
        result.EndsWith("Db", StringComparison.Ordinal).ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("---!!!---")]
    public void TenantDatabaseNameBuilder_InvalidCompanyName_ThrowsBadRequest(string companyName)
    {
        Should.Throw<BadRequestException>(() => TenantDatabaseNameBuilder.Build(companyName));
    }

    [Fact]
    public void UserEntity_OtpSetupAndPasswordChangeLifecycle_EnforcesInvariants()
    {
        var hasher = new PasswordHasher();
        var otpGenerator = new OneTimePasswordGenerator();
        string otp = otpGenerator.Generate();
        string otpHash = hasher.Hash(otp);

        var user = UserEntity.Create(
            "  Admin@Acme.COM ",
            "  Alice Owner ",
            UserRole.Admin,
            otpHash,
            DateTime.UtcNow.AddHours(24));

        user.Email.ShouldBe("admin@acme.com");
        user.FullName.ShouldBe("Alice Owner");
        user.MustChangePassword.ShouldBeTrue();
        user.IsActive.ShouldBeTrue();
        hasher.Verify(otp, user.OneTimePasswordHash!).ShouldBeTrue();

        // Standard ChangePassword cannot bypass initial OTP setup.
        Should.Throw<BadRequestException>(() => user.ChangePassword("hash", DateTime.UtcNow));

        string newHash = hasher.Hash("StrongPass@123");
        user.CompletePasswordSetupWithOtp(newHash, DateTime.UtcNow);

        user.MustChangePassword.ShouldBeFalse();
        user.OneTimePasswordHash.ShouldBeNull();
        user.OneTimePasswordExpiresAt.ShouldBeNull();
        user.PasswordHash.ShouldBe(newHash);
        hasher.Verify("StrongPass@123", user.PasswordHash!).ShouldBeTrue();

        // Deactivated user cannot change password or log in.
        user.Update(null, null, isActive: false);
        Should.Throw<ForbiddenException>(() => user.RecordLogin(DateTime.UtcNow));
    }
}
