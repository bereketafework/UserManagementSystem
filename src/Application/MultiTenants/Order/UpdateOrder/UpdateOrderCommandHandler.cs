// =============================================================================
// FILE    : UpdateOrderCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Order -> UpdateOrder
// PURPOSE : Loads the order (404 if missing), applies changes through entity
//           methods, saves.
// WHY     : Business rules (e.g. "completed orders are read-only", allowed
//           status transitions) live in OrderEntity; the handler only
//           coordinates. A single SaveChanges is already atomic, so no explicit
//           transaction is needed here.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.MultiTenants.Order;
using MediatR;
using Shared.ExceptionHandler.Exceptions;

namespace Application.MultiTenants.Order.UpdateOrder;

public sealed class UpdateOrderCommandHandler(
    IOrderRepository orderRepository,
    ITenantUnitOfWork unitOfWork) : IRequestHandler<UpdateOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(UpdateOrderCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        OrderEntity order = await orderRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Order with id '{request.Id}' was not found.");

        order.Update(request.CustomerName, request.OrderDate, request.TotalAmount, request.Notes);

        if (request.Status.HasValue)
        {
            order.ChangeStatus(request.Status.Value);
        }

        await orderRepository.UpdateAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return order.ToDto();
    }
}
