// =============================================================================
// FILE    : GetOrderByIdQueryHandler.cs
// LAYER   : Application -> MultiTenants -> Order -> GetOrderById
// PURPOSE : Returns the order DTO, or throws NotFoundException (-> HTTP 404 via
//           the global exception handler).
// WHY     : Throwing typed exceptions keeps controllers free of
//           if/else status-code logic.
// =============================================================================
using Domain.Common.Exceptions;
using Domain.MultiTenants.Order;
using MediatR;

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
