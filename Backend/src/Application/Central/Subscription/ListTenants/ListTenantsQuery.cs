// =============================================================================
// FILE    : ListTenantsQuery.cs
// LAYER   : Application -> Central -> Subscription -> ListTenants
// PURPOSE : Platform-operator view: every company with its status and the
//           products it currently has an active subscription for.
// =============================================================================
using MediatR;

namespace Application.Central.Subscription.ListTenants;

public sealed record ListTenantsQuery : IRequest<IReadOnlyList<TenantSummaryDto>>;
