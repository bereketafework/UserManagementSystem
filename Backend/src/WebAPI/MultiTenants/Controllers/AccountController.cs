// =============================================================================
// FILE    : AccountController.cs
// LAYER   : WebAPI -> MultiTenants -> Controllers
// PURPOSE : Workspace picker and switcher for a signed-in account. Accepts a
//           workspace-selection token (right after login) or an access token
//           (switching companies without typing the password again):
//             GET  /account/workspaces          companies of the account
//             POST /account/workspaces/select   { companyName } -> access token
//           No company is resolved for the request itself, so
//           TenantContextMiddleware is skipped.
// =============================================================================
using Application.MultiTenants.Auth.ListWorkspaces;
using Application.MultiTenants.Auth.Login;
using Application.MultiTenants.Auth.SelectWorkspace;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Attributes;
using WebAPI.Authorization;
using WebAPI.MultiTenants.Contracts.Auth;

namespace WebAPI.MultiTenants.Controllers;

[ApiController]
[SkipTenantResolution]
[Authorize(Policy = AuthorizationPolicies.AccountSession)]
[Produces("application/json")]
[Route(MultiTenantApiRoutes.Account)]
public sealed class AccountController(IMediator mediator) : ControllerBase
{
    [HttpGet(MultiTenantApiRoutes.Workspaces)]
    [ProducesResponseType<IReadOnlyList<WorkspaceDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListWorkspaces(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<WorkspaceDto> workspaces = await mediator.Send(new ListWorkspacesQuery(), cancellationToken);
        return Ok(workspaces);
    }

    [HttpPost(MultiTenantApiRoutes.SelectWorkspace)]
    [ProducesResponseType<LoginResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SelectWorkspace(
        [FromBody] SelectWorkspaceRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        LoginResponseDto result = await mediator.Send(new SelectWorkspaceCommand(request.CompanyName), cancellationToken);
        return Ok(result);
    }
}
