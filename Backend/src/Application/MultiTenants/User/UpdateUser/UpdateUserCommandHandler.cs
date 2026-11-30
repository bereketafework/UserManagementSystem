// =============================================================================
// FILE    : UpdateUserCommandHandler.cs
// LAYER   : Application -> MultiTenants -> User -> UpdateUser
// PURPOSE : Applies partial updates to a user in the current tenant database.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.UpdateUser;

public sealed class UpdateUserCommandHandler(
    IUserRepository userRepository,
    ITenantUnitOfWork unitOfWork) : IRequestHandler<UpdateUserCommand, UserDto>
{
    public async Task<UserDto> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        UserEntity user = await userRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"User with id '{request.Id}' was not found.");

        user.Update(request.FullName, request.Role, request.IsActive);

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

        return user.ToDto();
    }
}
