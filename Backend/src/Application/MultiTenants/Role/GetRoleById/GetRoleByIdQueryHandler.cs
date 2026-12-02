// =============================================================================
// FILE    : GetRoleByIdQueryHandler.cs
// LAYER   : Application -> MultiTenants -> Role -> GetRoleById
// PURPOSE : Loads the role and its user count (404 when missing).
// =============================================================================
using Domain.Common.Exceptions;
using Domain.MultiTenants.Role;
using MediatR;

namespace Application.MultiTenants.Role.GetRoleById;

public sealed class GetRoleByIdQueryHandler(IRoleRepository roleRepository)
    : IRequestHandler<GetRoleByIdQuery, RoleDto>
{
    public async Task<RoleDto> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        RoleEntity role = await roleRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Role with id '{request.Id}' was not found.");

        IReadOnlyDictionary<Guid, int> userCounts = await roleRepository.CountUsersPerRoleAsync(cancellationToken);
        return role.ToDto(userCounts.GetValueOrDefault(role.Id));
    }
}
