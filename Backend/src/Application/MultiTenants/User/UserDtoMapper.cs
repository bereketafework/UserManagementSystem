// =============================================================================
// FILE    : UserDtoMapper.cs
// LAYER   : Application -> MultiTenants -> User
// PURPOSE : Single mapping from UserEntity (+ its global account) to UserDto,
//           and the lookup that loads the accounts for a page of users.
// =============================================================================
using Application.MultiTenants.Role;
using Domain.Central.Account;
using Domain.MultiTenants.User;

namespace Application.MultiTenants.User;

internal static class UserDtoMapper
{
    public static UserDto ToDto(this UserEntity entity, UserAccountEntity? account) => new(
        entity.Id,
        entity.Email,
        entity.FullName,
        entity.Roles.ToSummaries(),
        entity.IsActive,
        account?.MustChangePassword ?? false,
        entity.LastLoginAt,
        account?.PasswordChangedAt,
        entity.CreatedAt,
        entity.UpdatedAt);

    public static async Task<UserDto> ToDtoAsync(
        this UserEntity entity,
        IUserAccountRepository accountRepository,
        CancellationToken cancellationToken)
    {
        UserAccountEntity? account = await accountRepository.GetByIdAsync(entity.Id, cancellationToken);
        return entity.ToDto(account);
    }
}
