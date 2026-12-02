// =============================================================================
// FILE    : UsersController.cs
// LAYER   : WebAPI -> MultiTenants -> Controllers
// PURPOSE : REST endpoints for the signed-in user's company. The tenant comes
//           only from the JWT `tenant_id` claim (TenantContextMiddleware), so a
//           user can never reach another company's data.
//             GET    /users                 list (search, roleId, isActive, paging)
//                                           (platform.users.read)
//             GET    /users/me              current user (any access token)
//             GET    /users/{id}            one user (platform.users.read)
//             POST   /users                 invite with roles (platform.users.manage)
//             PATCH  /users/{id}            update name / roles / active
//                                           (platform.users.manage)
//             DELETE /users/{id}            remove from this company
//                                           (platform.users.manage)
//             POST   /users/{id}/resend-otp new one-time password while the
//                                           account has no password yet
//                                           (platform.users.manage)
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
using Domain.Common.Access;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authorization;
using WebAPI.MultiTenants.Contracts.User;

namespace WebAPI.MultiTenants.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.TenantUser)]
[Produces("application/json")]
[Route(MultiTenantApiRoutes.Users)]
public sealed class UsersController(IMediator mediator) : ControllerBase
{
    [HasPermission(Permissions.Platform.UsersManage)]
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
            new RegisterUserCommand(request.Email, request.FullName, request.RoleIds),
            cancellationToken);

        return CreatedAtRoute(nameof(GetUserById), new { id = created.Id }, created);
    }

    [HasPermission(Permissions.Platform.UsersRead)]
    [HttpGet]
    [ProducesResponseType<PaginatedResponseDto<UserDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] Guid? roleId = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        PaginatedResponseDto<UserDto> result = await mediator.Send(
            new ListUsersQuery(pageNumber, pageSize, search, roleId, isActive),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken = default)
    {
        UserDto user = await mediator.Send(new GetCurrentUserQuery(), cancellationToken);
        return Ok(user);
    }

    [HasPermission(Permissions.Platform.UsersRead)]
    [HttpGet(MultiTenantApiRoutes.ById, Name = nameof(GetUserById))]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(Guid id, CancellationToken cancellationToken = default)
    {
        UserDto user = await mediator.Send(new GetUserByIdQuery(id), cancellationToken);
        return Ok(user);
    }

    [HasPermission(Permissions.Platform.UsersManage)]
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
            new UpdateUserCommand(id, request.FullName, request.IsActive, request.RoleIds),
            cancellationToken);

        return Ok(updated);
    }

    [HasPermission(Permissions.Platform.UsersManage)]
    [HttpDelete(MultiTenantApiRoutes.ById)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        await mediator.Send(new DeleteUserCommand(id), cancellationToken);
        return NoContent();
    }

    [HasPermission(Permissions.Platform.UsersManage)]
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
