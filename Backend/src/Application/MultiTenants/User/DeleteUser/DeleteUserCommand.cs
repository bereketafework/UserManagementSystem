// =============================================================================
// FILE    : DeleteUserCommand.cs
// LAYER   : Application -> MultiTenants -> User -> DeleteUser
// PURPOSE : Soft-deletes a user inside the current tenant database.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.User.DeleteUser;

public sealed record DeleteUserCommand(Guid Id) : IRequest;
