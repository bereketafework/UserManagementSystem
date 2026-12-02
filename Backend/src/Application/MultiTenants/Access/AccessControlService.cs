// =============================================================================
// FILE    : AccessControlService.cs
// LAYER   : Application -> MultiTenants -> Access
// PURPOSE : Implements IAccessControlService (see the interface for the why).
//           Two small queries per request at most: the company's subscriptions
//           and the caller's user row with roles. Memoized per request scope.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.MultiTenants.Role;
using Domain.Central.Subscription;
using Domain.Common.Access;
using Domain.MultiTenants.User;

namespace Application.MultiTenants.Access;

public sealed class AccessControlService(
    ITenantContext tenantContext,
    ICurrentUserAccessor currentUserAccessor,
    IUserRepository userRepository,
    ITenantSubscriptionRepository subscriptionRepository) : IAccessControlService
{
    private readonly Dictionary<Guid, IReadOnlyList<TenantSubscriptionEntity>> _subscriptions = [];
    private readonly Dictionary<(Guid TenantId, Guid UserId), AccessSnapshot> _snapshots = [];

    public async Task<IReadOnlyList<TenantSubscriptionEntity>> GetSubscriptionsAsync(CancellationToken cancellationToken = default)
    {
        Guid tenantId = tenantContext.TenantId;
        if (!_subscriptions.TryGetValue(tenantId, out IReadOnlyList<TenantSubscriptionEntity>? subscriptions))
        {
            subscriptions = await subscriptionRepository.ListByTenantAsync(tenantId, cancellationToken);
            _subscriptions[tenantId] = subscriptions;
        }

        return subscriptions;
    }

    public async Task<IReadOnlySet<string>> GetSubscribedProductsAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TenantSubscriptionEntity> subscriptions = await GetSubscriptionsAsync(cancellationToken);
        DateTime utcNow = DateTime.UtcNow;

        return AccessEvaluator.SubscribedProducts(
            subscriptions.Where(s => s.IsActiveAt(utcNow)).Select(s => s.ProductCode));
    }

    public async Task<AccessSnapshot> GetAccessAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        (Guid, Guid) key = (tenantContext.TenantId, userId);
        if (_snapshots.TryGetValue(key, out AccessSnapshot? cached))
        {
            return cached;
        }

        AccessSnapshot snapshot = await EvaluateAsync(userId, cancellationToken);
        _snapshots[key] = snapshot;
        return snapshot;
    }

    public Task<AccessSnapshot> GetCurrentUserAccessAsync(CancellationToken cancellationToken = default) =>
        GetAccessAsync(currentUserAccessor.GetRequiredUserId(), cancellationToken);

    private async Task<AccessSnapshot> EvaluateAsync(Guid userId, CancellationToken cancellationToken)
    {
        UserEntity? user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            var none = new HashSet<string>(StringComparer.Ordinal);
            return new AccessSnapshot(userId, IsActiveMember: false, [], none, none);
        }

        IReadOnlySet<string> subscribed = await GetSubscribedProductsAsync(cancellationToken);
        IReadOnlySet<string> permissions = AccessEvaluator.EffectivePermissions(
            user.Roles.Any(r => r.GrantsAllPermissions),
            user.Roles.SelectMany(r => r.Permissions),
            subscribed);

        return new AccessSnapshot(
            userId,
            IsActiveMember: true,
            user.Roles.ToSummaries(),
            permissions,
            AccessEvaluator.AccessibleProducts(permissions));
    }
}
