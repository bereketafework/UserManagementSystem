// =============================================================================
// FILE    : CreateRoleCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Role -> CreateRole
// PURPOSE : Unique name (409), permissions of subscribed products only (400),
//           then saves the role in the tenant database.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.MultiTenants.Access;
using Domain.Common.Exceptions;
using Domain.MultiTenants.Role;
using MediatR;

namespace Application.MultiTenants.Role.CreateRole;

public sealed class CreateRoleCommandHandler(
    IRoleRepository roleRepository,
    IAccessControlService accessControl,
    ITenantUnitOfWork unitOfWork) : IRequestHandler<CreateRoleCommand, RoleDto>
{
    public async Task<RoleDto> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await roleRepository.ExistsByNameAsync(request.Name, excludeId: null, cancellationToken))
        {
            throw new ConflictException($"A role named '{request.Name.Trim()}' already exists.");
        }

        await RolePermissionRules.EnsureProductsAreSubscribedAsync(accessControl, request.Permissions, cancellationToken);

        var role = RoleEntity.Create(request.Name, request.Description, request.Permissions);

        await roleRepository.AddAsync(role, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return role.ToDto(userCount: 0);
    }
}
