// =============================================================================
// FILE    : UpdateRoleCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Role -> UpdateRole
// PURPOSE : System roles are read-only (400); otherwise same rules as create.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.MultiTenants.Access;
using Domain.Common.Exceptions;
using Domain.MultiTenants.Role;
using MediatR;

namespace Application.MultiTenants.Role.UpdateRole;

public sealed class UpdateRoleCommandHandler(
    IRoleRepository roleRepository,
    IAccessControlService accessControl,
    ITenantUnitOfWork unitOfWork) : IRequestHandler<UpdateRoleCommand, RoleDto>
{
    public async Task<RoleDto> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        RoleEntity role = await roleRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Role with id '{request.Id}' was not found.");

        role.EnsureEditable();

        if (await roleRepository.ExistsByNameAsync(request.Name, excludeId: role.Id, cancellationToken))
        {
            throw new ConflictException($"A role named '{request.Name.Trim()}' already exists.");
        }

        await RolePermissionRules.EnsureProductsAreSubscribedAsync(accessControl, request.Permissions, cancellationToken);

        role.Update(request.Name, request.Description, request.Permissions);

        await roleRepository.UpdateAsync(role, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        IReadOnlyDictionary<Guid, int> userCounts = await roleRepository.CountUsersPerRoleAsync(cancellationToken);
        return role.ToDto(userCounts.GetValueOrDefault(role.Id));
    }
}
