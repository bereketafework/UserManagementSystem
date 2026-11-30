// =============================================================================
// FILE    : CentralApiRoutes.cs
// LAYER   : WebAPI -> Central -> Controllers
// PURPOSE : Route registry for CENTRAL endpoints (not tenant-specific).
// =============================================================================
namespace WebAPI.Central.Controllers;

public static class CentralApiRoutes
{
    public const string Version1 = "v1";
    public const string ServicePrefix = "user-management-service/central";

    public const string PublicRouteBase = $"{ServicePrefix}/public/";
    public const string PublicBaseV1 = PublicRouteBase + $"api/{Version1}";

    // ---- Public company registration ------------------------------------------
    public const string PublicTenants = PublicBaseV1 + "/tenants";
}
