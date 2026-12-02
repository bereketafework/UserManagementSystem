// =============================================================================
// FILE    : ProductsController.cs
// LAYER   : WebAPI -> Central -> Controllers
// PURPOSE : Public product catalog (registration page):
//             GET /products -> [{ code, name, description }]
// =============================================================================
using Application.Central.Subscription;
using Application.Central.Subscription.ListProducts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Central.Controllers;

[AllowAnonymous]
[ApiController]
[Produces("application/json")]
[Route(CentralApiRoutes.PublicProducts)]
public sealed class ProductsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProductDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ProductDto> products = await mediator.Send(new ListProductsQuery(), cancellationToken);
        return Ok(products);
    }
}
