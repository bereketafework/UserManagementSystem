// =============================================================================
// FILE    : DeleteUserCommandHandler.cs
// LAYER   : Application -> MultiTenants -> User -> DeleteUser
// PURPOSE : Soft-deletes a user in the current tenant database.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.DeleteUser;

public sealed class DeleteUserCommandHandler(
    IUserRepository userRepository,
    ITenantUnitOfWork unitOfWork,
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

        user.MarkAsDeleted(currentUserId);

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await userRepository.UpdateAsync(user, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            unitOfWork.DiscardPendingChanges();
            throw;
        }
    }
}
