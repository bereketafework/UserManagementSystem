// =============================================================================
// FILE    : OrdersController.cs
// LAYER   : WebAPI -> MultiTenants -> Controllers   (SAMPLE FEATURE)
// PURPOSE : REST endpoints for orders. UI screen: "Orders" (list + form).
//             GET    /orders            -> ListOrdersQuery     (200, paged)
//             GET    /orders/{id}       -> GetOrderByIdQuery   (200 / 404)
//             POST   /orders            -> CreateOrderCommand  (201 / 400 / 409)
//             PATCH  /orders/{id}       -> UpdateOrderCommand  (200 / 400 / 404)
//             DELETE /orders/{id}       -> DeleteOrderCommand  (204 / 404)
// WHY / RULES
//   - THIN controller: map HTTP contract -> command/query -> IMediator.Send.
//     No business logic, no DbContext, no try/catch (GlobalExceptionHandler
//     turns exceptions into ProblemDetails HTTP error responses).
//   - Routes come from MultiTenantApiRoutes (never hard-coded strings):
//     [Route(Orders)] on the controller, relative templates on actions.
//   - [Authorize] by default; tenant is resolved by TenantContextMiddleware
//     from the JWT `tenant_id` claim or the X-Tenant-Id header.
//   - [ProducesResponseType] documents responses in Swagger.
// =============================================================================
using Application.Abstractions.DTOs;
using Application.MultiTenants.Order;
using Application.MultiTenants.Order.CreateOrder;
using Application.MultiTenants.Order.DeleteOrder;
using Application.MultiTenants.Order.GetOrderById;
using Application.MultiTenants.Order.ListOrders;
using Application.MultiTenants.Order.UpdateOrder;
using Domain.MultiTenants.Order;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.MultiTenants.Contracts.Order;

namespace WebAPI.MultiTenants.Controllers;

[Authorize]
[ApiController]
[Produces("application/json")]
[Route(MultiTenantApiRoutes.Orders)]
public sealed class OrdersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PaginatedResponseDto<OrderDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] OrderStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        PaginatedResponseDto<OrderDto> result = await mediator.Send(
            new ListOrdersQuery(pageNumber, pageSize, search, status), cancellationToken);
        return Ok(result);
    }

    [HttpGet(MultiTenantApiRoutes.ById, Name = nameof(GetById))]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        OrderDto order = await mediator.Send(new GetOrderByIdQuery(id), cancellationToken);
        return Ok(order);
    }

    [HttpPost]
    [ProducesResponseType<OrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var command = new CreateOrderCommand(
            request.OrderNumber,
            request.CustomerName,
            request.OrderDate,
            request.TotalAmount,
            request.Notes);

        OrderDto created = await mediator.Send(command, cancellationToken);
        return CreatedAtRoute(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPatch(MultiTenantApiRoutes.ById)]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateOrderRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var command = new UpdateOrderCommand(
            id,
            request.CustomerName,
            request.OrderDate,
            request.TotalAmount,
            request.Notes,
            request.Status);

        OrderDto updated = await mediator.Send(command, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete(MultiTenantApiRoutes.ById)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        await mediator.Send(new DeleteOrderCommand(id), cancellationToken);
        return NoContent();
    }
}
