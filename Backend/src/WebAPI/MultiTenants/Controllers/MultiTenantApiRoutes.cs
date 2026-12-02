// =============================================================================
// FILE    : MultiTenantApiRoutes.cs
// LAYER   : WebAPI -> MultiTenants -> Controllers
// PURPOSE : Route registry for TENANT endpoints (auth, account workspaces,
//           access, roles, user management and company branding).
//           No route carries a tenant id: sign-in uses email + password (and
//           optionally the company name) and protected endpoints use the JWT
//           `tenant_id` claim.
// =============================================================================
namespace WebAPI.MultiTenants.Controllers;

public static class MultiTenantApiRoutes
{
    public const string Version1 = "v1";
    public const string ServicePrefix = "user-management-service/tenant";

    public const string ProtectedRouteBase = $"{ServicePrefix}/protected/";
    public const string PublicRouteBase = $"{ServicePrefix}/public/";

    public const string ProtectedBaseV1 = ProtectedRouteBase + $"api/{Version1}";
    public const string PublicBaseV1 = PublicRouteBase + $"api/{Version1}";

    // Relative action templates
    public const string ById = "{id:guid}";
    public const string UserResendOtp = "{id:guid}/resend-otp";
    public const string CompanyBrandingLogo = "logo";
    public const string Workspaces = "workspaces";
    public const string SelectWorkspace = "workspaces/select";
    public const string MyAccess = "me";
    public const string PermissionCatalog = "permissions";

    // ---- Auth endpoints (public; email + password)
    public const string Auth = PublicBaseV1 + "/auth";

    // ---- Account endpoints (any signed-in account; company chosen or not)
    public const string Account = ProtectedBaseV1 + "/account";

    // ---- Access endpoints (protected; tenant from the JWT)
    public const string Access = ProtectedBaseV1 + "/access";

    // ---- Role management endpoints (protected; tenant from the JWT)
    public const string Roles = ProtectedBaseV1 + "/roles";

    // ---- User management endpoints (protected; tenant from the JWT)
    public const string Users = ProtectedBaseV1 + "/users";

    // ---- Company branding endpoints (protected; tenant from the JWT)
    public const string CompanyBranding = ProtectedBaseV1 + "/company/branding";
}
