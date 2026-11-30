// =============================================================================
// FILE    : UserDto.cs
// LAYER   : Application -> MultiTenants -> User
// PURPOSE : Public response DTO for tenant users (never exposes hashes).
// =============================================================================
using Domain.MultiTenants.User;

namespace Application.MultiTenants.User;

public sealed record UserDto(
    Guid Id,
    string Email,
    string FullName,
    UserRole Role,
    bool IsActive,
    bool MustChangePassword,
    DateTime? LastLoginAt,
    DateTime? PasswordChangedAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
