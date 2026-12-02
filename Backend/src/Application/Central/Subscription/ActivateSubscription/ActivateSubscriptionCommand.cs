// =============================================================================
// FILE    : ActivateSubscriptionCommand.cs
// LAYER   : Application -> Central -> Subscription -> ActivateSubscription
// PURPOSE : Starts or renews a company's subscription to a product (platform
//           operator / billing). ExpiresAt null = no end date.
//           Takes effect on the company's next request.
// =============================================================================
using MediatR;

namespace Application.Central.Subscription.ActivateSubscription;

public sealed record ActivateSubscriptionCommand(
    Guid TenantId,
    string ProductCode,
    DateTime? ExpiresAt) : IRequest<SubscriptionDto>;
