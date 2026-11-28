// =============================================================================
// FILE    : IDomainEvent.cs
// LAYER   : Domain -> Common
// PURPOSE : Marker for something meaningful that happened INSIDE this service
//           (e.g. "order submitted"). Raised by entities via
//           BaseEntity.RaiseDomainEvent(...).
// WHY     : Domain events are in-process (MediatR notifications) and are
//           published by the unit of work only AFTER the transaction commits.
//           Integration events for OTHER services go through the Outbox.
//           No MediatR reference here - the Domain stays framework-free; the
//           Application layer wraps events in DomainEventNotification<T>.
// HANDLE  : public sealed class X : INotificationHandler<DomainEventNotification<MyEvent>>
// =============================================================================
namespace Domain.Common;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
