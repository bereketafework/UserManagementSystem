// =============================================================================
// FILE    : GetCurrentUserQueryHandler.cs
// LAYER   : Application -> MultiTenants -> User -> GetCurrentUser
// PURPOSE : Resolves the current user via ICurrentUserAccessor and loads their
//           profile from the current tenant database.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.Account;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler(
    IUserRepository userRepository,
    IUserAccountRepository accountRepository,
    ICurrentUserAccessor currentUserAccessor) : IRequestHandler<GetCurrentUserQuery, UserDto>
{
    public async Task<UserDto> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid userId = currentUserAccessor.GetRequiredUserId();
        UserEntity user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User with id '{userId}' was not found.");

        return await user.ToDtoAsync(accountRepository, cancellationToken);
    }
}
