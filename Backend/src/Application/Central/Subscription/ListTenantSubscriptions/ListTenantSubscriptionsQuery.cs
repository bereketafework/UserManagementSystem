// =============================================================================
// FILE    : ListTenantSubscriptionsQuery.cs
// LAYER   : Application -> Central -> Subscription -> ListTenantSubscriptions
// PURPOSE : Platform-operator view of one company's subscriptions (all states).
// =============================================================================
using MediatR;

namespace Application.Central.Subscription.ListTenantSubscriptions;

public sealed record ListTenantSubscriptionsQuery(Guid TenantId) : IRequest<IReadOnlyList<SubscriptionDto>>;
