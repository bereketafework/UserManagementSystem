// =============================================================================
// FILE    : AuthorizationPolicies.cs
// LAYER   : WebAPI -> Authorization
// PURPOSE : Names of the authorization policies used with
//           [Authorize(Policy = ...)] and the claims they require.
//             TenantAdministrator : JWT must carry role "admin"
//                                   (claim "role" or ClaimTypes.Role).
// WHY     : Registering tenants creates databases, so "any signed-in user" is
//           not enough. Policies are registered in WebAPIDependencyInjection.
// =============================================================================
namespace WebAPI.Authorization;

public static class AuthorizationPolicies
{
    public const string TenantAdministrator = nameof(TenantAdministrator);

    public const string TenantAdministratorRole = "admin";
}
