// =============================================================================
// FILE    : UserDto.cs
// LAYER   : Application -> MultiTenants -> User
// PURPOSE : Public response DTO for a company's user (never exposes hashes).
//           Name, roles, active flag and last sign-in are per company;
//           MustChangePassword / PasswordChangedAt come from the global account.
// =============================================================================
using Application.MultiTenants.Role;

namespace Application.MultiTenants.User;

public sealed record UserDto(
    Guid Id,
    string Email,
    string FullName,
    IReadOnlyList<RoleSummaryDto> Roles,
    bool IsActive,
    bool MustChangePassword,
    DateTime? LastLoginAt,
    DateTime? PasswordChangedAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
