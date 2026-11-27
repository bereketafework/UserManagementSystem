// =============================================================================
// FILE    : DeleteOrderCommand.cs
// LAYER   : Application -> MultiTenants -> Order -> DeleteOrder
// PURPOSE : Command to (soft) delete an order. `IRequest` with no result type
//           = the handler returns nothing (controller answers 204 NoContent).
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Order.DeleteOrder;

public sealed record DeleteOrderCommand(Guid Id) : IRequest;
