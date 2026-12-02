// =============================================================================
// FILE    : CancelSubscriptionCommand.cs
// LAYER   : Application -> Central -> Subscription -> CancelSubscription
// PURPOSE : Ends a company's subscription to a product now. The product's
//           permissions stop being effective on the company's next request;
//           roles keep them stored, so renewing restores access.
// =============================================================================
using MediatR;

namespace Application.Central.Subscription.CancelSubscription;

public sealed record CancelSubscriptionCommand(Guid TenantId, string ProductCode) : IRequest;
