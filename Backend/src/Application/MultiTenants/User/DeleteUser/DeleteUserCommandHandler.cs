// =============================================================================
// FILE    : DeleteUserCommandHandler.cs
// LAYER   : Application -> MultiTenants -> User -> DeleteUser
// PURPOSE : Removes a person from the CURRENT company only: soft-deletes the
//           company user and deletes the central membership. The global account
//           and the person's other companies are untouched.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Common;
using Domain.Central.Account;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.DeleteUser;

public sealed class DeleteUserCommandHandler(
    IUserRepository userRepository,
    ITenantMembershipRepository membershipRepository,
    ITenantContext tenantContext,
    ICentralUnitOfWork centralUnitOfWork,
    ITenantUnitOfWork tenantUnitOfWork,
    ICurrentUserAccessor currentUserAccessor) : IRequestHandler<DeleteUserCommand>
{
    public async Task Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid? currentUserId = currentUserAccessor.GetUserId();
        if (currentUserId == request.Id)
        {
            throw new BadRequestException("You cannot delete your own user account.");
        }

        UserEntity user = await userRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"User with id '{request.Id}' was not found.");

        await UserRoleRules.EnsureCompanyKeepsAnAdministratorAsync(
            userRepository, user, remainsActiveAdministrator: false, cancellationToken);

        user.MarkAsDeleted(currentUserId);

        await CrossDatabaseTransaction.ExecuteAsync(centralUnitOfWork, tenantUnitOfWork, async () =>
        {
            await userRepository.UpdateAsync(user, cancellationToken);

            TenantMembershipEntity? membership = await membershipRepository.GetAsync(
                user.Id, tenantContext.TenantId, cancellationToken);

            if (membership is not null)
            {
                await membershipRepository.DeleteAsync(membership, cancellationToken);
            }
        },
        beforeCommit: null,
        cancellationToken);
    }
}
