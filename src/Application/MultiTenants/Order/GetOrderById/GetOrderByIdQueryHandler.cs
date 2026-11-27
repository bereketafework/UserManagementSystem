// =============================================================================
// FILE    : GetOrderByIdQueryHandler.cs
// LAYER   : Application -> MultiTenants -> Order -> GetOrderById
// PURPOSE : Returns the order DTO, or throws NotFoundException (-> HTTP 404 via
//           the HST shared exception middleware).
// WHY     : Throwing typed HST exceptions keeps controllers free of
//           if/else status-code logic.
// =============================================================================
using Domain.MultiTenants.Order;
using MediatR;
using Shared.ExceptionHandler.Exceptions;

namespace Application.MultiTenants.Order.GetOrderById;

public sealed class GetOrderByIdQueryHandler(IOrderRepository orderRepository)
    : IRequestHandler<GetOrderByIdQuery, OrderDto>
{
    public async Task<OrderDto> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        OrderEntity order = await orderRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Order with id '{request.Id}' was not found.");

        return order.ToDto();
    }
}
