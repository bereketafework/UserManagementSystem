// =============================================================================
// FILE    : AuthorizationPolicies.cs
// LAYER   : WebAPI -> Authorization
// PURPOSE : Policy names used by [Authorize(Policy = ...)] on the controllers.
//             CompanyAdministrator - JWT role "tenant_admin" (manage users)
//             TenantUser           - any signed-in user of the company
//           Neither accepts a password-reset token.
// =============================================================================
namespace WebAPI.Authorization;

public static class AuthorizationPolicies
{
    public const string CompanyAdministrator = nameof(CompanyAdministrator);
    public const string TenantUser = nameof(TenantUser);

    public const string CompanyAdministratorRole = "tenant_admin";
}
