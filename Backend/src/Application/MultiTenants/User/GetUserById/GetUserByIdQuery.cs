// =============================================================================
// FILE    : GetUserByIdQuery.cs
// LAYER   : Application -> MultiTenants -> User -> GetUserById
// PURPOSE : Query to fetch one user in the current tenant database.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.User.GetUserById;

public sealed record GetUserByIdQuery(Guid Id) : IRequest<UserDto>;
