// =============================================================================
// FILE    : GetCurrentUserQuery.cs
// LAYER   : Application -> MultiTenants -> User -> GetCurrentUser
// PURPOSE : Fetches the currently authenticated user's profile in the active tenant.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.User.GetCurrentUser;

public sealed record GetCurrentUserQuery : IRequest<UserDto>;
