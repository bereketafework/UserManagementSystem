// =============================================================================
// FILE    : CompanyRegistrationController.cs
// LAYER   : WebAPI -> Central -> Controllers
// PURPOSE : Public company (tenant) self-registration endpoint:
//             POST /tenants/register -> RegisterCompanyCommand (201 / 400 / 409)
//           Creates <CompanyName>Db, makes the company email its Administrator
//           (reusing the account when the email already has one), subscribes the
//           company to the chosen products and emails sign-in instructions.
// =============================================================================
using Application.Central.External.Tenant.RegisterCompany;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Central.Contracts.Tenant;

namespace WebAPI.Central.Controllers;

[AllowAnonymous]
[ApiController]
[Produces("application/json")]
[Route(CentralApiRoutes.PublicTenants)]
public sealed class CompanyRegistrationController(IMediator mediator) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<RegisterCompanyResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterCompany(
        [FromBody] RegisterCompanyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        RegisterCompanyResponseDto registered = await mediator.Send(
            new RegisterCompanyCommand(
                request.CompanyName,
                request.CompanyEmail,
                request.AdminFullName,
                request.DefaultLocale,
                request.Products),
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, registered);
    }
}
