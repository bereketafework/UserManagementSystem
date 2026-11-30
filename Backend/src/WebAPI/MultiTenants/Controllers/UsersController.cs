// =============================================================================
// FILE    : UsersController.cs
// LAYER   : WebAPI -> MultiTenants -> Controllers
// PURPOSE : REST endpoints for the signed-in user's company. The tenant comes
//           only from the JWT `tenant_id` claim (TenantContextMiddleware), so a
//           user can never reach another company's data.
//             GET    /users                 list (search, role, isActive, paging)
//             GET    /users/me              current user
//             GET    /users/{id}            one user
//             POST   /users                 invite (admin)
//             PATCH  /users/{id}            update name / role / active (admin)
//             DELETE /users/{id}            delete (admin)
//             POST   /users/{id}/resend-otp new one-time password (admin)
// =============================================================================
using Application.Abstractions.DTOs;
using Application.MultiTenants.User;
using Application.MultiTenants.User.DeleteUser;
using Application.MultiTenants.User.GetCurrentUser;
using Application.MultiTenants.User.GetUserById;
using Application.MultiTenants.User.ListUsers;
using Application.MultiTenants.User.RegisterUser;
using Application.MultiTenants.User.ResendUserOtp;
using Application.MultiTenants.User.UpdateUser;
using Domain.MultiTenants.User;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authorization;
using WebAPI.MultiTenants.Contracts.User;

namespace WebAPI.MultiTenants.Controllers;

[Authorize]
[ApiController]
[Produces("application/json")]
[Route(MultiTenantApiRoutes.Users)]
public sealed class UsersController(IMediator mediator) : ControllerBase
{
    [Authorize(Policy = AuthorizationPolicies.CompanyAdministrator)]
    [HttpPost]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        UserDto created = await mediator.Send(
            new RegisterUserCommand(request.Email, request.FullName, request.Role),
            cancellationToken);

        return CreatedAtRoute(nameof(GetUserById), new { id = created.Id }, created);
    }

    [Authorize(Policy = AuthorizationPolicies.TenantUser)]
    [HttpGet]
    [ProducesResponseType<PaginatedResponseDto<UserDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] UserRole? role = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        PaginatedResponseDto<UserDto> result = await mediator.Send(
            new ListUsersQuery(pageNumber, pageSize, search, role, isActive),
            cancellationToken);

        return Ok(result);
    }

    [Authorize(Policy = AuthorizationPolicies.TenantUser)]
    [HttpGet("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken = default)
    {
        UserDto user = await mediator.Send(new GetCurrentUserQuery(), cancellationToken);
        return Ok(user);
    }

    [Authorize(Policy = AuthorizationPolicies.TenantUser)]
    [HttpGet(MultiTenantApiRoutes.ById, Name = nameof(GetUserById))]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(Guid id, CancellationToken cancellationToken = default)
    {
        UserDto user = await mediator.Send(new GetUserByIdQuery(id), cancellationToken);
        return Ok(user);
    }

    [Authorize(Policy = AuthorizationPolicies.CompanyAdministrator)]
    [HttpPatch(MultiTenantApiRoutes.ById)]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        UserDto updated = await mediator.Send(
            new UpdateUserCommand(id, request.FullName, request.Role, request.IsActive),
            cancellationToken);

        return Ok(updated);
    }

    [Authorize(Policy = AuthorizationPolicies.CompanyAdministrator)]
    [HttpDelete(MultiTenantApiRoutes.ById)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        await mediator.Send(new DeleteUserCommand(id), cancellationToken);
        return NoContent();
    }

    [Authorize(Policy = AuthorizationPolicies.CompanyAdministrator)]
    [HttpPost(MultiTenantApiRoutes.UserResendOtp)]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResendOtp(Guid id, CancellationToken cancellationToken = default)
    {
        UserDto user = await mediator.Send(new ResendUserOtpCommand(id), cancellationToken);
        return Ok(user);
    }
}
