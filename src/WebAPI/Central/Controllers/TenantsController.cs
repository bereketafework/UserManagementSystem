// =============================================================================
// FILE    : TenantsController.cs
// LAYER   : WebAPI -> Central -> Controllers
// PURPOSE : Tenant administration (CENTRAL endpoints - no tenant header needed):
//             POST  /tenants              -> RegisterTenantCommand      (201 / 400 / 409)
//             GET   /tenants              -> ListTenantsQuery           (200, paged)
//             GET   /tenants/{id}         -> GetTenantByIdQuery         (200 / 404)
//             PATCH /tenants/{id}/status  -> ChangeTenantStatusCommand  (200 / 400 / 404)
// SECURITY: Policy TenantAdministrator = JWT with role "admin". No token ->
//           401, token without the role -> 403.
// NOTE    : Registration provisions the tenant database synchronously, so the
//           POST can take a few seconds.
// =============================================================================
using Application.Abstractions.DTOs;
using Application.Central.External.Tenant;
using Application.Central.External.Tenant.ChangeTenantStatus;
using Application.Central.External.Tenant.GetTenantById;
using Application.Central.External.Tenant.ListTenants;
using Application.Central.External.Tenant.RegisterTenant;
using Domain.Central.External.Tenant;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authorization;
using WebAPI.Central.Contracts.Tenant;

namespace WebAPI.Central.Controllers;

[Authorize(Policy = AuthorizationPolicies.TenantAdministrator)]
[ApiController]
[Produces("application/json")]
[Route(CentralApiRoutes.Tenants)]
public sealed class TenantsController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<TenantDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterTenantRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        TenantDto tenant = await mediator.Send(
            new RegisterTenantCommand(request.DisplayName, request.TimeZone, request.DefaultLocale),
            cancellationToken);

        return CreatedAtRoute(nameof(GetTenantById), new { id = tenant.TenantId }, tenant);
    }

    [HttpGet]
    [ProducesResponseType<PaginatedResponseDto<TenantDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] TenantStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        PaginatedResponseDto<TenantDto> result = await mediator.Send(
            new ListTenantsQuery(pageNumber, pageSize, search, status), cancellationToken);
        return Ok(result);
    }

    [HttpGet(CentralApiRoutes.ById, Name = nameof(GetTenantById))]
    [ProducesResponseType<TenantDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTenantById(Guid id, CancellationToken cancellationToken = default)
    {
        TenantDto tenant = await mediator.Send(new GetTenantByIdQuery(id), cancellationToken);
        return Ok(tenant);
    }

    [HttpPatch(CentralApiRoutes.TenantStatus)]
    [ProducesResponseType<TenantDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeTenantStatusRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        TenantDto tenant = await mediator.Send(new ChangeTenantStatusCommand(id, request.Status), cancellationToken);
        return Ok(tenant);
    }
}
