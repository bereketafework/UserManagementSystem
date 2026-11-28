// =============================================================================
// FILE    : DomainEventNotification.cs
// LAYER   : Application -> Abstractions -> Messaging
// PURPOSE : Wraps a Domain IDomainEvent in a MediatR INotification so handlers
//           can react to it in-process.
// WHY     : Keeps the Domain project free of MediatR. The unit of work
//           (Infrastructure/Common/Database/UnitOfWorkBase.cs) wraps and
//           publishes events after the transaction commits.
// HANDLE  : public sealed class SendMailWhenOrderSubmittedHandler
//               : INotificationHandler<DomainEventNotification<OrderSubmittedEvent>>
// =============================================================================
using Domain.Common;
using MediatR;

namespace Application.Abstractions.Messaging;

public sealed record DomainEventNotification<TDomainEvent>(TDomainEvent DomainEvent) : INotification
    where TDomainEvent : IDomainEvent;

public static class DomainEventNotification
{
    // Builds DomainEventNotification<TConcreteEvent> for an event known only at runtime.
    public static INotification Wrap(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        Type notificationType = typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType());
        return (INotification)Activator.CreateInstance(notificationType, domainEvent)!;
    }
}
