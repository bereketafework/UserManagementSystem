// =============================================================================
// FILE    : TenantValidationRules.cs
// LAYER   : Application -> Central -> External -> Tenant
// PURPOSE : Shared validation predicates for tenant/company registration.
// =============================================================================
using System.Globalization;

namespace Application.Central.External.Tenant;

internal static class TenantValidationRules
{
    public static bool ContainAsciiAlphanumeric(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Any(char.IsAsciiLetterOrDigit);

    public static bool BeKnownCulture(string? locale) =>
        CultureInfo.GetCultures(CultureTypes.AllCultures)
            .Any(c => c.Name.Length > 0 && string.Equals(c.Name, locale!.Trim(), StringComparison.OrdinalIgnoreCase));
}
