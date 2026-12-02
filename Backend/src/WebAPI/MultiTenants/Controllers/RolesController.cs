// =============================================================================
// FILE    : RolesController.cs
// LAYER   : WebAPI -> MultiTenants -> Controllers
// PURPOSE : Roles of the signed-in user's company (tenant from the JWT):
//             GET    /roles        list (platform.roles.read)
//             GET    /roles/{id}   one role (platform.roles.read)
//             POST   /roles        create (platform.roles.manage)
//             PUT    /roles/{id}   replace name/description/permissions
//                                  (platform.roles.manage)
//             DELETE /roles/{id}   delete an unused custom role
//                                  (platform.roles.manage)
//           A role may only contain permissions of subscribed products.
// =============================================================================
using Application.MultiTenants.Role;
using Application.MultiTenants.Role.CreateRole;
using Application.MultiTenants.Role.DeleteRole;
using Application.MultiTenants.Role.GetRoleById;
using Application.MultiTenants.Role.ListRoles;
using Application.MultiTenants.Role.UpdateRole;
using Domain.Common.Access;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authorization;
using WebAPI.MultiTenants.Contracts.Role;

namespace WebAPI.MultiTenants.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.TenantUser)]
[Produces("application/json")]
[Route(MultiTenantApiRoutes.Roles)]
public sealed class RolesController(IMediator mediator) : ControllerBase
{
    [HasPermission(Permissions.Platform.RolesRead)]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RoleDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<RoleDto> roles = await mediator.Send(new ListRolesQuery(), cancellationToken);
        return Ok(roles);
    }

    [HasPermission(Permissions.Platform.RolesRead)]
    [HttpGet(MultiTenantApiRoutes.ById, Name = nameof(GetRoleById))]
    [ProducesResponseType<RoleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoleById(Guid id, CancellationToken cancellationToken = default)
    {
        RoleDto role = await mediator.Send(new GetRoleByIdQuery(id), cancellationToken);
        return Ok(role);
    }

    [HasPermission(Permissions.Platform.RolesManage)]
    [HttpPost]
    [ProducesResponseType<RoleDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] SaveRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        RoleDto created = await mediator.Send(
            new CreateRoleCommand(request.Name, request.Description, request.Permissions),
            cancellationToken);

        return CreatedAtRoute(nameof(GetRoleById), new { id = created.Id }, created);
    }

    [HasPermission(Permissions.Platform.RolesManage)]
    [HttpPut(MultiTenantApiRoutes.ById)]
    [ProducesResponseType<RoleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] SaveRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        RoleDto updated = await mediator.Send(
            new UpdateRoleCommand(id, request.Name, request.Description, request.Permissions),
            cancellationToken);

        return Ok(updated);
    }

    [HasPermission(Permissions.Platform.RolesManage)]
    [HttpDelete(MultiTenantApiRoutes.ById)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        await mediator.Send(new DeleteRoleCommand(id), cancellationToken);
        return NoContent();
    }
}
