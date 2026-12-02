// =============================================================================
// FILE    : UpdateUserCommandHandler.cs
// LAYER   : Application -> MultiTenants -> User -> UpdateUser
// PURPOSE : Applies the update in the tenant database and mirrors the active
//           flag to the central membership (so an inactive company is no longer
//           offered at sign-in). Refuses to remove the last Administrator.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Common;
using Domain.Central.Account;
using Domain.Common.Exceptions;
using Domain.MultiTenants.Role;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.UpdateUser;

public sealed class UpdateUserCommandHandler(
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IUserAccountRepository accountRepository,
    ITenantMembershipRepository membershipRepository,
    ITenantContext tenantContext,
    ICentralUnitOfWork centralUnitOfWork,
    ITenantUnitOfWork tenantUnitOfWork) : IRequestHandler<UpdateUserCommand, UserDto>
{
    public async Task<UserDto> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        UserEntity user = await userRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"User with id '{request.Id}' was not found.");

        IReadOnlyList<RoleEntity>? roles = request.RoleIds is null
            ? null
            : await UserRoleRules.LoadRolesAsync(roleRepository, request.RoleIds, cancellationToken);

        bool remainsActive = request.IsActive ?? user.IsActive;
        bool remainsAdministrator = roles?.Any(r => r.Id == SystemRoles.AdministratorId)
            ?? user.HasRole(SystemRoles.AdministratorId);

        await UserRoleRules.EnsureCompanyKeepsAnAdministratorAsync(
            userRepository, user, remainsActive && remainsAdministrator, cancellationToken);

        bool activeChanged = request.IsActive.HasValue && request.IsActive.Value != user.IsActive;

        user.Update(request.FullName, request.IsActive);
        if (roles is not null)
        {
            user.AssignRoles(roles);
        }

        await CrossDatabaseTransaction.ExecuteAsync(centralUnitOfWork, tenantUnitOfWork, async () =>
        {
            await userRepository.UpdateAsync(user, cancellationToken);

            if (activeChanged)
            {
                TenantMembershipEntity? membership = await membershipRepository.GetAsync(
                    user.Id, tenantContext.TenantId, cancellationToken);

                if (membership is not null)
                {
                    membership.SetActive(user.IsActive);
                    await membershipRepository.UpdateAsync(membership, cancellationToken);
                }
            }
        },
        beforeCommit: null,
        cancellationToken);

        return await user.ToDtoAsync(accountRepository, cancellationToken);
    }
}
