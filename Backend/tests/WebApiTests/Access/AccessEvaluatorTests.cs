// =============================================================================
// FILE    : AccessEvaluatorTests.cs
// LAYER   : tests -> WebApiTests -> Access   (pure unit tests, no database)
// PURPOSE : The rule "effective permissions = role permissions x subscribed
//           products", in isolation: the same role gives different access in
//           a company with every product and in a company with ERP only.
// =============================================================================
using Domain.Common.Access;
using Shouldly;

namespace WebApiTests.Access;

public sealed class AccessEvaluatorTests
{
    private static readonly string[] AccountantAndTeacher =
    [
        Permissions.Platform.UsersRead,
        Permissions.Erp.FinanceManage,
        Permissions.Lms.CoursesManage,
    ];

    [Fact]
    public void SameRoles_GiveDifferentAccess_DependingOnTheCompanysSubscriptions()
    {
        IReadOnlySet<string> everything = AccessEvaluator.SubscribedProducts([ProductCodes.Erp, ProductCodes.Lms, ProductCodes.Emr]);
        IReadOnlySet<string> erpOnly = AccessEvaluator.SubscribedProducts([ProductCodes.Erp]);

        IReadOnlySet<string> inCompanyA = AccessEvaluator.EffectivePermissions(false, AccountantAndTeacher, everything);
        IReadOnlySet<string> inCompanyB = AccessEvaluator.EffectivePermissions(false, AccountantAndTeacher, erpOnly);

        inCompanyA.ShouldBe(AccountantAndTeacher, ignoreOrder: true);
        AccessEvaluator.AccessibleProducts(inCompanyA).ShouldBe([ProductCodes.Erp, ProductCodes.Lms], ignoreOrder: true);

        inCompanyB.ShouldBe([Permissions.Platform.UsersRead, Permissions.Erp.FinanceManage], ignoreOrder: true);
        AccessEvaluator.AccessibleProducts(inCompanyB).ShouldBe([ProductCodes.Erp]);
    }

    [Fact]
    public void Administrator_GetsEveryPermissionOfSubscribedProductsOnly()
    {
        IReadOnlySet<string> erpOnly = AccessEvaluator.SubscribedProducts([ProductCodes.Erp]);

        IReadOnlySet<string> admin = AccessEvaluator.EffectivePermissions(grantsAllPermissions: true, [], erpOnly);

        admin.ShouldBe(
            PermissionCatalog.All
                .Where(p => p.ProductCode is ProductCodes.Platform or ProductCodes.Erp)
                .Select(p => p.Code),
            ignoreOrder: true);
        AccessEvaluator.AccessibleProducts(admin).ShouldBe([ProductCodes.Erp]);
    }

    [Fact]
    public void Platform_IsAlwaysSubscribed_AndUnknownCodesAreIgnored()
    {
        IReadOnlySet<string> nothingBought = AccessEvaluator.SubscribedProducts(["crm", " ERP "]);
        nothingBought.ShouldBe([ProductCodes.Platform, ProductCodes.Erp], ignoreOrder: true);

        IReadOnlySet<string> effective = AccessEvaluator.EffectivePermissions(
            false,
            ["erp.ghosts.summon", Permissions.Platform.RolesRead, Permissions.Emr.PatientsRead],
            AccessEvaluator.SubscribedProducts([]));

        effective.ShouldBe([Permissions.Platform.RolesRead]);
        AccessEvaluator.AccessibleProducts(effective).ShouldBeEmpty();
    }

    [Fact]
    public void EveryPermission_BelongsToAKnownProduct()
    {
        PermissionCatalog.All.Select(p => p.Code).ShouldBeUnique();
        PermissionCatalog.All.ShouldAllBe(p => ProductCatalog.Find(p.ProductCode) != null);
        PermissionCatalog.All.ShouldAllBe(p => p.Code.StartsWith(p.ProductCode + ".", StringComparison.Ordinal));
    }
}
