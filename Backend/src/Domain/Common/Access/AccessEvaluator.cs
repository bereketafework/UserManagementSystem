// =============================================================================
// FILE    : AccessEvaluator.cs
// LAYER   : Domain -> Common -> Access
// PURPOSE : The single rule that decides what a person may do in a company:
//
//             subscribed = { platform } + products with an active subscription
//             granted    = all permissions (a role with GrantsAllPermissions)
//                          or the union of the person's role permissions
//             effective  = granted permissions whose product is subscribed
//             products   = non-core products of the effective permissions
//
// WHY     : The same person can hold the same role in two companies; only the
//           company's subscriptions decide whether e.g. LMS permissions count.
//           Pure functions - no I/O - so the rule is unit-tested in isolation.
// =============================================================================
namespace Domain.Common.Access;

public static class AccessEvaluator
{
    public static IReadOnlySet<string> SubscribedProducts(IEnumerable<string> activeSubscriptionProductCodes)
    {
        ArgumentNullException.ThrowIfNull(activeSubscriptionProductCodes);

        var products = new HashSet<string>(StringComparer.Ordinal) { ProductCodes.Platform };
        foreach (string code in activeSubscriptionProductCodes)
        {
            if (ProductCatalog.Find(code) is { } product)
            {
                products.Add(product.Code);
            }
        }

        return products;
    }

    public static IReadOnlySet<string> EffectivePermissions(
        bool grantsAllPermissions,
        IEnumerable<string> grantedPermissions,
        IReadOnlySet<string> subscribedProducts)
    {
        ArgumentNullException.ThrowIfNull(grantedPermissions);
        ArgumentNullException.ThrowIfNull(subscribedProducts);

        IEnumerable<PermissionDefinition> granted = grantsAllPermissions
            ? PermissionCatalog.All
            : grantedPermissions
                .Select(PermissionCatalog.Find)
                .OfType<PermissionDefinition>();

        return granted
            .Where(p => subscribedProducts.Contains(p.ProductCode))
            .Select(p => p.Code)
            .ToHashSet(StringComparer.Ordinal);
    }

    // Products the person can open (the core platform is implied and not listed).
    public static IReadOnlySet<string> AccessibleProducts(IEnumerable<string> effectivePermissions)
    {
        ArgumentNullException.ThrowIfNull(effectivePermissions);

        return effectivePermissions
            .Select(PermissionCatalog.Find)
            .OfType<PermissionDefinition>()
            .Select(p => p.ProductCode)
            .Where(code => !string.Equals(code, ProductCodes.Platform, StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal);
    }
}
