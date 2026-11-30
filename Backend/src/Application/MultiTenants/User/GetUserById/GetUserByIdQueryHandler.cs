// =============================================================================
// FILE    : GetUserByIdQueryHandler.cs
// LAYER   : Application -> MultiTenants -> User -> GetUserById
// PURPOSE : Retrieves a user by id in the current tenant database.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.GetUserById;

public sealed class GetUserByIdQueryHandler(
    IUserRepository userRepository) : IRequestHandler<GetUserByIdQuery, UserDto>
{
    public async Task<UserDto> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        UserEntity user = await userRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"User with id '{request.Id}' was not found.");

        return user.ToDto();
    }
}
