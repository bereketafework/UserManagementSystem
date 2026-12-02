// =============================================================================
// FILE    : IAccessControlService.cs
// LAYER   : Application -> MultiTenants -> Access
// PURPOSE : Answers "what may this person do in the CURRENT company?" from live
//           data: the person's roles (tenant DB) and the company's
//           subscriptions (central DB), combined by AccessEvaluator.
// USED BY : WebAPI permission checks ([HasPermission]), sign-in (token
//           snapshot) and role validation (only subscribed products).
// SCOPE   : Results are memoized for the current request only, so role or
//           subscription changes apply to the very next request.
// =============================================================================
using Application.MultiTenants.Role;
using Domain.Central.Subscription;

namespace Application.MultiTenants.Access;

public sealed record AccessSnapshot(
    Guid UserId,
    bool IsActiveMember,
    IReadOnlyList<RoleSummaryDto> Roles,
    IReadOnlySet<string> Permissions,
    IReadOnlySet<string> Products)
{
    public bool Has(string permission) => Permissions.Contains(permission);

    public IReadOnlyList<string> SortedPermissions() => [.. Permissions.Order(StringComparer.Ordinal)];

    public IReadOnlyList<string> SortedProducts() => [.. Products.Order(StringComparer.Ordinal)];
}

public interface IAccessControlService
{
    // All subscription rows of the current company (active or not).
    Task<IReadOnlyList<TenantSubscriptionEntity>> GetSubscriptionsAsync(CancellationToken cancellationToken = default);

    // "platform" + products with an active subscription right now.
    Task<IReadOnlySet<string>> GetSubscribedProductsAsync(CancellationToken cancellationToken = default);

    // Access of any user of the current company (empty when the user is missing or inactive).
    Task<AccessSnapshot> GetAccessAsync(Guid userId, CancellationToken cancellationToken = default);

    // Access of the signed-in caller (JWT `user_id`).
    Task<AccessSnapshot> GetCurrentUserAccessAsync(CancellationToken cancellationToken = default);
}
