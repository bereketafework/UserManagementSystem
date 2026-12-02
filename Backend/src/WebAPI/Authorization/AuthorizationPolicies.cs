// =============================================================================
// FILE    : AuthorizationPolicies.cs
// LAYER   : WebAPI -> Authorization
// PURPOSE : Named policies used by [Authorize(Policy = ...)]:
//             TenantUser       - signed in to a company (token_use = access)
//             AccountSession   - signed-in account, company chosen or not
//                                (access or workspace_selection token); only for
//                                listing / selecting / switching workspaces
//             PlatformOperator - X-Api-Key of the platform operator (internal
//                                subscription API), never a user token
//           Fine-grained checks use [HasPermission("platform.users.manage")].
//           A password-reset token is accepted by none of them.
// =============================================================================
namespace WebAPI.Authorization;

public static class AuthorizationPolicies
{
    public const string TenantUser = nameof(TenantUser);
    public const string AccountSession = nameof(AccountSession);
    public const string PlatformOperator = nameof(PlatformOperator);
}
