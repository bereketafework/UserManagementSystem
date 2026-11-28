// =============================================================================
// FILE    : CreateOrderCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Order -> CreateOrder
// PURPOSE : The use case "create order":
//             1. business check (order number must be unique in this tenant)
//             2. build the entity through its factory (invariants enforced)
//             3. save the order AND an OrderCreatedEvent outbox row in ONE
//                transaction (Outbox pattern - never lose an event, never
//                publish an event for data that was rolled back)
//             4. return a DTO
// WHY     : Handlers ORCHESTRATE - they hold no SQL (repository) and no HTTP
//           (controller). This is the reference implementation to copy for
//           new "create" use cases.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Abstractions.Messaging;
using Application.MultiTenants.Order.Events;
using Domain.Common.Exceptions;
using Domain.MultiTenants.Order;
using MediatR;

namespace Application.MultiTenants.Order.CreateOrder;

public sealed class CreateOrderCommandHandler(
    IOrderRepository orderRepository,
    ITenantUnitOfWork unitOfWork,
    ITenantContext tenantContext) : IRequestHandler<CreateOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        bool duplicate = await orderRepository.ExistsByOrderNumberAsync(request.OrderNumber.Trim(), null, cancellationToken);
        if (duplicate)
        {
            throw new ConflictException($"Order number '{request.OrderNumber}' already exists.");
        }

        var order = OrderEntity.Create(
            request.OrderNumber,
            request.CustomerName,
            request.OrderDate,
            request.TotalAmount,
            request.Notes);

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await orderRepository.AddAsync(order, cancellationToken);
            await unitOfWork.AddToOutboxAsync(BuildOrderCreatedMessage(order, tenantContext.TenantId), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            unitOfWork.DiscardPendingChanges();
            throw;
        }

        return order.ToDto();
    }

    private static OutboxMessage BuildOrderCreatedMessage(OrderEntity order, Guid tenantId)
    {
        var payload = new OrderCreatedEvent(order.Id, tenantId, order.OrderNumber, order.TotalAmount, DateTime.UtcNow);

        return OutboxMessage.Create(payload, OrderEventRoutes.Exchange, OrderEventRoutes.OrderCreated, tenantId);
    }
}
