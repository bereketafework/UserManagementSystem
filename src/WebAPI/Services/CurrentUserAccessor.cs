// =============================================================================
// FILE    : CurrentUserAccessor.cs
// LAYER   : WebAPI -> Services
// PURPOSE : Implements ICurrentUserAccessor by reading the JWT claims of the
//           current HTTP request (`user_id`, falling back to NameIdentifier).
// WHY     : Lives in WebAPI because it depends on HttpContext. Application and
//           Infrastructure (audit interceptor) use the interface only.
// =============================================================================
using System.Security.Claims;
using Application.Abstractions.Interfaces;
using Shared.ExceptionHandler.Exceptions;

namespace WebAPI.Services;

public sealed class CurrentUserAccessor(IHttpContextAccessor httpContextAccessor) : ICurrentUserAccessor
{
    private const string UserIdClaim = "user_id";

    public Guid? GetUserId()
    {
        ClaimsPrincipal? user = httpContextAccessor.HttpContext?.User;
        string? value = user?.FindFirst(UserIdClaim)?.Value ?? user?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(value, out Guid userId) && userId != Guid.Empty ? userId : null;
    }

    public Guid GetRequiredUserId()
    {
        return GetUserId() ?? throw new UnauthorizedException("A valid user id claim is required.");
    }
}
