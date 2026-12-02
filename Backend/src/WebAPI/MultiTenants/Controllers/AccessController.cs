// =============================================================================
// FILE    : AccessController.cs
// LAYER   : WebAPI -> MultiTenants -> Controllers
// PURPOSE : What the signed-in person can do in their current company:
//             GET /access/me           roles, effective permissions, products
//                                      (subscribed? accessible?)
//             GET /access/permissions  permission catalog by product, flagged
//                                      with the company's subscriptions
//                                      (role editor; needs platform.roles.read)
// =============================================================================
using Application.MultiTenants.Access;
using Application.MultiTenants.Access.GetMyAccess;
using Application.MultiTenants.Access.ListPermissions;
using Domain.Common.Access;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authorization;

namespace WebAPI.MultiTenants.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.TenantUser)]
[Produces("application/json")]
[Route(MultiTenantApiRoutes.Access)]
public sealed class AccessController(IMediator mediator) : ControllerBase
{
    [HttpGet(MultiTenantApiRoutes.MyAccess)]
    [ProducesResponseType<MyAccessDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyAccess(CancellationToken cancellationToken = default)
    {
        MyAccessDto access = await mediator.Send(new GetMyAccessQuery(), cancellationToken);
        return Ok(access);
    }

    [HasPermission(Permissions.Platform.RolesRead)]
    [HttpGet(MultiTenantApiRoutes.PermissionCatalog)]
    [ProducesResponseType<IReadOnlyList<PermissionGroupDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListPermissions(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PermissionGroupDto> groups = await mediator.Send(new ListPermissionsQuery(), cancellationToken);
        return Ok(groups);
    }
}
