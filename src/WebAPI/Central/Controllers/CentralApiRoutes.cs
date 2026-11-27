// =============================================================================
// FILE    : CentralApiRoutes.cs
// LAYER   : WebAPI -> Central -> Controllers
// PURPOSE : Route registry for CENTRAL endpoints (not tenant-specific).
// WHY     : HST rule "don't hard-code endpoints in controllers" - every route is
//           a constant here. TenantContextMiddleware uses ServicePrefix to SKIP
//           tenant resolution for central routes.
// FORMAT  : <service>/central/<protected|public|internal>/api/v1/<resource>
// =============================================================================
namespace WebAPI.Central.Controllers;

public static class CentralApiRoutes
{
    public const string Version1 = "v1";
    public const string ServicePrefix = "template-service/central";

    public const string ProtectedRouteBase = $"{ServicePrefix}/protected/";
    public const string PublicRouteBase = $"{ServicePrefix}/public/";
    public const string InternalRouteBase = $"{ServicePrefix}/internal/";

    public const string ProtectedBaseV1 = ProtectedRouteBase + $"api/{Version1}";
    public const string PublicBaseV1 = PublicRouteBase + $"api/{Version1}";
    public const string InternalBaseV1 = InternalRouteBase + $"api/{Version1}";
}
