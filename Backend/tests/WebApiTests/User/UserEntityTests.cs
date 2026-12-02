// =============================================================================
// FILE    : UserEntityTests.cs
// LAYER   : tests -> WebApiTests -> User   (pure unit tests, no database)
// PURPOSE : Verifies the domain invariants of global accounts (OTP password
//           lifecycle), company users and roles, product subscriptions, and
//           TenantDatabaseNameBuilder formatting rules.
// =============================================================================
using Domain.Central.Account;
using Domain.Central.Subscription;
using Domain.Common.Access;
using Domain.Common.Exceptions;
using Domain.MultiTenants.Role;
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
    public void UserAccount_OtpSetupAndPasswordChangeLifecycle_EnforcesInvariants()
    {
        var hasher = new PasswordHasher();
        string otp = new OneTimePasswordGenerator().Generate();

        var account = UserAccountEntity.Create("  Admin@Acme.COM ", "  Alice Owner ", hasher.Hash(otp), DateTime.UtcNow.AddHours(24));

        account.Email.ShouldBe("admin@acme.com");
        account.FullName.ShouldBe("Alice Owner");
        account.MustChangePassword.ShouldBeTrue();
        account.IsActive.ShouldBeTrue();
        hasher.Verify(otp, account.OneTimePasswordHash!).ShouldBeTrue();

        // Standard ChangePassword cannot bypass the initial OTP setup.
        Should.Throw<BadRequestException>(() => account.ChangePassword("hash", DateTime.UtcNow));

        // While setup is pending a company may send a new one-time password.
        account.ReissueOneTimePassword(hasher.Hash("second-otp"), DateTime.UtcNow.AddHours(24));
        hasher.Verify("second-otp", account.OneTimePasswordHash!).ShouldBeTrue();

        string newHash = hasher.Hash("StrongPass@123");
        account.CompletePasswordSetupWithOtp(newHash, DateTime.UtcNow);

        account.MustChangePassword.ShouldBeFalse();
        account.OneTimePasswordHash.ShouldBeNull();
        account.OneTimePasswordExpiresAt.ShouldBeNull();
        account.PasswordHash.ShouldBe(newHash);

        // Once a password exists, no company can replace it with a one-time password:
        // the account may belong to other companies too.
        Should.Throw<BadRequestException>(() => account.ReissueOneTimePassword("hash", DateTime.UtcNow.AddHours(1)));
        account.PasswordHash.ShouldBe(newHash);
    }

    [Fact]
    public void CompanyUser_UsesTheAccountId_AndNeedsAtLeastOneRole()
    {
        Guid accountId = Guid.CreateVersion7();
        RoleEntity accountant = RoleEntity.Create("Accountant", null, [Permissions.Erp.FinanceRead]);
        RoleEntity auditor = RoleEntity.Create("Auditor", null, [Permissions.Erp.FinanceRead]);

        var user = UserEntity.Create(accountId, " Carol@Example.com ", "Carol", [accountant]);

        user.Id.ShouldBe(accountId);
        user.Email.ShouldBe("carol@example.com");
        user.HasRole(accountant.Id).ShouldBeTrue();

        user.AssignRoles([auditor, accountant]);
        user.Roles.Select(r => r.Name).ShouldBe(["Accountant", "Auditor"], ignoreOrder: true);

        user.AssignRoles([auditor]);
        user.HasRole(accountant.Id).ShouldBeFalse();

        Should.Throw<BadRequestException>(() => user.AssignRoles([]));

        // A deactivated company user cannot enter that company.
        user.Update(fullName: null, isActive: false);
        Should.Throw<ForbiddenException>(() => user.RecordLogin(DateTime.UtcNow));
    }

    [Fact]
    public void Role_NormalizesPermissions_AndRejectsUnknownCodes()
    {
        RoleEntity role = RoleEntity.Create(
            " Clerk ",
            "  ",
            [" ERP.Finance.Read ", Permissions.Erp.FinanceRead, Permissions.Erp.InventoryRead]);

        role.Name.ShouldBe("Clerk");
        role.Description.ShouldBeNull();
        role.IsSystem.ShouldBeFalse();
        role.Permissions.ShouldBe([Permissions.Erp.FinanceRead, Permissions.Erp.InventoryRead]);

        Should.Throw<BadRequestException>(() => RoleEntity.Create("Ghost", null, ["erp.ghosts.summon"]));
    }

    [Fact]
    public void Subscription_IsActiveOnlyWhileRunning_AndRenewsInPlace()
    {
        DateTime now = DateTime.UtcNow;
        var subscription = TenantSubscriptionEntity.Create(Guid.NewGuid(), " LMS ", now, expiresAt: now.AddDays(30));

        subscription.ProductCode.ShouldBe(ProductCodes.Lms);
        subscription.IsActiveAt(now).ShouldBeTrue();
        subscription.IsActiveAt(now.AddDays(31)).ShouldBeFalse();

        subscription.Cancel(now.AddDays(1));
        subscription.IsActiveAt(now.AddDays(2)).ShouldBeFalse();

        subscription.Activate(now.AddDays(3), expiresAt: null);
        subscription.IsActiveAt(now.AddYears(5)).ShouldBeTrue();
        subscription.StartedAt.ShouldBe(now.AddDays(3));

        Should.Throw<BadRequestException>(() => subscription.Activate(now, expiresAt: now.AddDays(-1)));
        Should.Throw<BadRequestException>(() => TenantSubscriptionEntity.Create(Guid.NewGuid(), ProductCodes.Platform, now, null));
    }
}
