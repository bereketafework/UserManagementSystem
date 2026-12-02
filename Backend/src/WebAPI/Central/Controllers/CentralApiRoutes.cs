// =============================================================================
// FILE    : CentralApiRoutes.cs
// LAYER   : WebAPI -> Central -> Controllers
// PURPOSE : Route registry for CENTRAL endpoints (not tenant-specific).
//             public   - anonymous (company registration, product catalog)
//             internal - platform operator / billing, X-Api-Key required
// =============================================================================
namespace WebAPI.Central.Controllers;

public static class CentralApiRoutes
{
    public const string Version1 = "v1";
    public const string ServicePrefix = "user-management-service/central";

    public const string PublicRouteBase = $"{ServicePrefix}/public/";
    public const string PublicBaseV1 = PublicRouteBase + $"api/{Version1}";

    public const string InternalRouteBase = $"{ServicePrefix}/internal/";
    public const string InternalBaseV1 = InternalRouteBase + $"api/{Version1}";

    // Relative action templates
    public const string TenantSubscriptions = "{tenantId:guid}/subscriptions";
    public const string TenantSubscriptionByProduct = "{tenantId:guid}/subscriptions/{productCode}";

    // ---- Public company registration ------------------------------------------
    public const string PublicTenants = PublicBaseV1 + "/tenants";

    // ---- Public product catalog -----------------------------------------------
    public const string PublicProducts = PublicBaseV1 + "/products";

    // ---- Internal: tenants and their product subscriptions --------------------
    public const string InternalTenants = InternalBaseV1 + "/tenants";
}
