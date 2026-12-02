// =============================================================================
// FILE    : ProductCatalog.cs
// LAYER   : Domain -> Common -> Access
// PURPOSE : The products a company can use. "platform" (users, roles, branding)
//           is the core of this service and every company has it; ERP, LMS and
//           EMR must be subscribed to (TenantSubscriptionEntity).
// WHY     : Products and their permissions are defined in code so every check
//           is type-safe and the catalog is identical in all tenant databases.
//           Codes are stored in the database - never rename them, only append.
// =============================================================================
using System.Globalization;

namespace Domain.Common.Access;

public sealed record ProductDefinition(string Code, string Name, string Description, bool IsCore);

public static class ProductCodes
{
    public const string Platform = "platform";
    public const string Erp = "erp";
    public const string Lms = "lms";
    public const string Emr = "emr";
}

public static class ProductCatalog
{
    public const int CodeMaxLength = 50;

    public static readonly ProductDefinition Platform = new(
        ProductCodes.Platform,
        "Platform",
        "Users, roles and company settings. Included with every company.",
        IsCore: true);

    public static readonly ProductDefinition Erp = new(
        ProductCodes.Erp,
        "ERP",
        "Enterprise resource planning: finance, inventory, procurement and HR.",
        IsCore: false);

    public static readonly ProductDefinition Lms = new(
        ProductCodes.Lms,
        "LMS",
        "Learning management: courses, enrollments and grading.",
        IsCore: false);

    public static readonly ProductDefinition Emr = new(
        ProductCodes.Emr,
        "EMR",
        "Electronic medical records: patients, encounters and prescriptions.",
        IsCore: false);

    public static IReadOnlyList<ProductDefinition> All { get; } = [Platform, Erp, Lms, Emr];

    // Products a company can buy (everything except the core platform).
    public static IReadOnlyList<ProductDefinition> Subscribable { get; } = [.. All.Where(p => !p.IsCore)];

    public static string NormalizeCode(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        return CultureInfo.InvariantCulture.TextInfo.ToLower(code.Trim());
    }

    public static ProductDefinition? Find(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        string normalized = NormalizeCode(code);
        return All.FirstOrDefault(p => string.Equals(p.Code, normalized, StringComparison.Ordinal));
    }

    public static bool IsSubscribable(string? code) => Find(code) is { IsCore: false };
}
