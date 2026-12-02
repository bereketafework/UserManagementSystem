// =============================================================================
// FILE    : PermissionCatalog.cs
// LAYER   : Domain -> Common -> Access
// PURPOSE : Every permission that a role can grant. A permission belongs to
//           exactly ONE product; it is only effective in a company that
//           subscribes to that product (see AccessEvaluator).
// FORMAT  : <product>.<area>.<action>, e.g. "erp.finance.manage".
//           Codes are stored in role rows - never rename them, only append.
// =============================================================================
using System.Globalization;

namespace Domain.Common.Access;

public sealed record PermissionDefinition(string Code, string ProductCode, string Name, string Description);

public static class Permissions
{
    public static class Platform
    {
        public const string UsersRead = "platform.users.read";
        public const string UsersManage = "platform.users.manage";
        public const string RolesRead = "platform.roles.read";
        public const string RolesManage = "platform.roles.manage";
        public const string BrandingManage = "platform.branding.manage";
    }

    public static class Erp
    {
        public const string FinanceRead = "erp.finance.read";
        public const string FinanceManage = "erp.finance.manage";
        public const string InventoryRead = "erp.inventory.read";
        public const string InventoryManage = "erp.inventory.manage";
        public const string ProcurementManage = "erp.procurement.manage";
        public const string HrManage = "erp.hr.manage";
    }

    public static class Lms
    {
        public const string CoursesRead = "lms.courses.read";
        public const string CoursesManage = "lms.courses.manage";
        public const string EnrollmentsManage = "lms.enrollments.manage";
        public const string GradesManage = "lms.grades.manage";
    }

    public static class Emr
    {
        public const string PatientsRead = "emr.patients.read";
        public const string PatientsManage = "emr.patients.manage";
        public const string EncountersManage = "emr.encounters.manage";
        public const string PrescriptionsManage = "emr.prescriptions.manage";
    }
}

public static class PermissionCatalog
{
    public const int CodeMaxLength = 100;

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Permissions.Platform.UsersRead, ProductCodes.Platform, "View users", "See the people of the company and their roles."),
        new(Permissions.Platform.UsersManage, ProductCodes.Platform, "Manage users", "Invite, edit, deactivate and remove people."),
        new(Permissions.Platform.RolesRead, ProductCodes.Platform, "View roles", "See roles and the permissions they grant."),
        new(Permissions.Platform.RolesManage, ProductCodes.Platform, "Manage roles", "Create, edit and delete roles."),
        new(Permissions.Platform.BrandingManage, ProductCodes.Platform, "Manage branding", "Change the company logo, colors and theme."),

        new(Permissions.Erp.FinanceRead, ProductCodes.Erp, "View finance", "See ledgers, invoices and reports."),
        new(Permissions.Erp.FinanceManage, ProductCodes.Erp, "Manage finance", "Post journals, issue invoices and record payments."),
        new(Permissions.Erp.InventoryRead, ProductCodes.Erp, "View inventory", "See stock levels and movements."),
        new(Permissions.Erp.InventoryManage, ProductCodes.Erp, "Manage inventory", "Receive, transfer and adjust stock."),
        new(Permissions.Erp.ProcurementManage, ProductCodes.Erp, "Manage procurement", "Create and approve purchase orders."),
        new(Permissions.Erp.HrManage, ProductCodes.Erp, "Manage HR", "Maintain employees, leave and payroll."),

        new(Permissions.Lms.CoursesRead, ProductCodes.Lms, "View courses", "Browse courses and learning material."),
        new(Permissions.Lms.CoursesManage, ProductCodes.Lms, "Manage courses", "Create and publish courses."),
        new(Permissions.Lms.EnrollmentsManage, ProductCodes.Lms, "Manage enrollments", "Enroll and remove learners."),
        new(Permissions.Lms.GradesManage, ProductCodes.Lms, "Manage grades", "Grade assessments and issue certificates."),

        new(Permissions.Emr.PatientsRead, ProductCodes.Emr, "View patients", "See patient demographics and history."),
        new(Permissions.Emr.PatientsManage, ProductCodes.Emr, "Manage patients", "Register and update patients."),
        new(Permissions.Emr.EncountersManage, ProductCodes.Emr, "Manage encounters", "Record visits, vitals and clinical notes."),
        new(Permissions.Emr.PrescriptionsManage, ProductCodes.Emr, "Manage prescriptions", "Prescribe and renew medication."),
    ];

    private static readonly Dictionary<string, PermissionDefinition> ByCode =
        All.ToDictionary(p => p.Code, StringComparer.Ordinal);

    public static string NormalizeCode(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        return CultureInfo.InvariantCulture.TextInfo.ToLower(code.Trim());
    }

    public static PermissionDefinition? Find(string? code) =>
        !string.IsNullOrWhiteSpace(code) && ByCode.TryGetValue(NormalizeCode(code), out PermissionDefinition? permission)
            ? permission
            : null;

    public static bool IsKnown(string? code) => Find(code) is not null;

    public static IEnumerable<PermissionDefinition> ForProduct(string productCode) =>
        All.Where(p => string.Equals(p.ProductCode, productCode, StringComparison.Ordinal));
}
