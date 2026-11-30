// =============================================================================
// FILE    : UserDtoMapper.cs
// LAYER   : Application -> MultiTenants -> User
// PURPOSE : Single mapping extension from UserEntity to UserDto.
// =============================================================================
using Domain.MultiTenants.User;

namespace Application.MultiTenants.User;

internal static class UserDtoMapper
{
    public static UserDto ToDto(this UserEntity entity) => new(
        entity.Id,
        entity.Email,
        entity.FullName,
        entity.Role,
        entity.IsActive,
        entity.MustChangePassword,
        entity.LastLoginAt,
        entity.PasswordChangedAt,
        entity.CreatedAt,
        entity.UpdatedAt);
}
