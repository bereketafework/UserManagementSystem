// =============================================================================
// FILE    : SubscriptionStatus.cs
// LAYER   : Domain -> Central -> Subscription
// PURPOSE : State of a company's product subscription. Stored as an integer -
//           never renumber, only append.
// =============================================================================
namespace Domain.Central.Subscription;

public enum SubscriptionStatus
{
    Active = 1,
    Cancelled = 2,
}
