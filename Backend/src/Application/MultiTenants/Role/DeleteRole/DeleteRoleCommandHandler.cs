// =============================================================================
// FILE    : DeleteRoleCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Role -> DeleteRole
// PURPOSE : 400 for system roles, 409 while users still hold the role (so
//           nobody silently loses access), otherwise soft-deletes it.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Common.Exceptions;
using Domain.MultiTenants.Role;
using MediatR;

namespace Application.MultiTenants.Role.DeleteRole;

public sealed class DeleteRoleCommandHandler(
    IRoleRepository roleRepository,
    ITenantUnitOfWork unitOfWork,
    ICurrentUserAccessor currentUserAccessor) : IRequestHandler<DeleteRoleCommand>
{
    public async Task Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        RoleEntity role = await roleRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Role with id '{request.Id}' was not found.");

        role.EnsureEditable();

        IReadOnlyDictionary<Guid, int> userCounts = await roleRepository.CountUsersPerRoleAsync(cancellationToken);
        int holders = userCounts.GetValueOrDefault(role.Id);
        if (holders > 0)
        {
            throw new ConflictException(
                $"'{role.Name}' is still assigned to {holders} user(s). Give them another role before deleting it.");
        }

        role.MarkAsDeleted(currentUserAccessor.GetUserId());

        await roleRepository.UpdateAsync(role, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
