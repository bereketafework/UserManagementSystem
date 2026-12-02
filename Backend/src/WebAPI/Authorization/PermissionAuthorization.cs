// =============================================================================
// FILE    : PermissionAuthorization.cs
// LAYER   : WebAPI -> Authorization
// PURPOSE : [HasPermission("platform.users.manage")] on a controller action.
//             HasPermissionAttribute   - names a policy "Permission:<code>"
//             PermissionPolicyProvider - builds that policy on demand: access
//                                        token + PermissionRequirement
//             PermissionAuthorizationHandler - asks IAccessControlService for
//                                        the caller's EFFECTIVE permissions in
//                                        the current company (roles x
//                                        subscriptions, live data)
// WHY     : The permission claims inside the token are only a snapshot for
//           other apps; here a removed role or an ended subscription applies to
//           the very next request.
// ORDER   : Needs the tenant, so TenantContextMiddleware runs before
//           UseAuthorization (see Program.cs).
// =============================================================================
using Application.MultiTenants.Access;
using Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace WebAPI.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class HasPermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "Permission:";

    public HasPermissionAttribute(string permission)
        : base(PolicyPrefix + permission)
    {
        Permission = permission;
    }

    public string Permission { get; }
}

public sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;

public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        ArgumentNullException.ThrowIfNull(policyName);

        if (!policyName.StartsWith(HasPermissionAttribute.PolicyPrefix, StringComparison.Ordinal))
        {
            return await base.GetPolicyAsync(policyName);
        }

        string permission = policyName[HasPermissionAttribute.PolicyPrefix.Length..];
        return new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireClaim(JwtTokenGenerator.TokenUseClaim, JwtTokenGenerator.AccessTokenUse)
            .AddRequirements(new PermissionRequirement(permission))
            .Build();
    }
}

public sealed class PermissionAuthorizationHandler(IAccessControlService accessControl)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);

        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        AccessSnapshot access = await accessControl.GetCurrentUserAccessAsync();
        if (access.Has(requirement.Permission))
        {
            context.Succeed(requirement);
        }
    }
}
