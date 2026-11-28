// =============================================================================
// FILE    : MultiTenantApiRoutes.cs
// LAYER   : WebAPI -> MultiTenants -> Controllers
// PURPOSE : Route registry for TENANT endpoints. Controllers use these
//           constants in [HttpGet(MultiTenantApiRoutes.Orders)] etc.
// WHY     : One file shows the full API surface of the service; renaming a
//           path is a one-line change; no typos between controllers.
// FORMAT  : <service>/tenant/<protected|public|internal>/api/v1/<resource>
//             protected = JWT required (default)
//             public    = anonymous (TenantContextMiddleware skips "/public/")
//             internal  = service-to-service calls
// ADD     : one constant per resource, kebab-case plural nouns.
// =============================================================================
namespace WebAPI.MultiTenants.Controllers;

public static class MultiTenantApiRoutes
{
    public const string Version1 = "v1";
    public const string ServicePrefix = "template-service/tenant";

    public const string ProtectedRouteBase = $"{ServicePrefix}/protected/";
    public const string PublicRouteBase = $"{ServicePrefix}/public/";
    public const string InternalRouteBase = $"{ServicePrefix}/internal/";

    public const string ProtectedBaseV1 = ProtectedRouteBase + $"api/{Version1}";
    public const string PublicBaseV1 = PublicRouteBase + $"api/{Version1}";
    public const string InternalBaseV1 = InternalRouteBase + $"api/{Version1}";

    // Relative action template shared by every controller: "<base>/{id}"
    public const string ById = "{id:guid}";

    // ---- Orders (sample feature) - used as the controller's [Route] ----------
    public const string Orders = ProtectedBaseV1 + "/orders";
}
