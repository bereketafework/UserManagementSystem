// =============================================================================
// FILE    : AuthController.cs
// LAYER   : WebAPI -> MultiTenants -> Controllers
// PURPOSE : Public sign-in endpoints:
//             POST .../auth/login            { companyName, email, password }
//             POST .../auth/change-password  { companyName, email, currentPassword, newPassword }
//           The company name selects the tenant (resolved in the handlers), so
//           TenantContextMiddleware is skipped here.
// =============================================================================
using Application.MultiTenants.Auth.ChangePassword;
using Application.MultiTenants.Auth.Login;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Attributes;
using WebAPI.MultiTenants.Contracts.Auth;

namespace WebAPI.MultiTenants.Controllers;

[AllowAnonymous]
[ApiController]
[SkipTenantResolution]
[Produces("application/json")]
[Route(MultiTenantApiRoutes.Auth)]
public sealed class AuthController(IMediator mediator) : ControllerBase
{
    [HttpPost("login")]
    [ProducesResponseType<LoginResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        LoginResponseDto result = await mediator.Send(
            new LoginCommand(request.CompanyName, request.Email, request.Password),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("change-password")]
    [ProducesResponseType<ChangePasswordResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ChangePasswordResponseDto result = await mediator.Send(
            new ChangePasswordCommand(request.CompanyName, request.Email, request.CurrentPassword, request.NewPassword),
            cancellationToken);

        return Ok(result);
    }
}
