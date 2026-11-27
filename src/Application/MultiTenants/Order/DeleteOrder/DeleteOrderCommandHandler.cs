// =============================================================================
// FILE    : DeleteOrderCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Order -> DeleteOrder
// PURPOSE : SOFT delete - sets DeletedAt/DeletedBy (BaseEntity.MarkAsDeleted)
//           instead of removing the row.
// WHY     : Keeps audit history and references intact. TenantDbContext has a
//           global query filter that hides rows where DeletedAt is not null,
//           so deleted orders disappear from every query automatically.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.MultiTenants.Order;
using MediatR;
using Shared.ExceptionHandler.Exceptions;

namespace Application.MultiTenants.Order.DeleteOrder;

public sealed class DeleteOrderCommandHandler(
    IOrderRepository orderRepository,
    ITenantUnitOfWork unitOfWork,
    ICurrentUserAccessor currentUser) : IRequestHandler<DeleteOrderCommand>
{
    public async Task Handle(DeleteOrderCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        OrderEntity order = await orderRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Order with id '{request.Id}' was not found.");

        order.MarkAsDeleted(currentUser.GetUserId());

        await orderRepository.UpdateAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
