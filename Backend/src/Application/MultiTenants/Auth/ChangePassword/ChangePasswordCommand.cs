// =============================================================================
// FILE    : ChangePasswordCommand.cs
// LAYER   : Application -> MultiTenants -> Auth -> ChangePassword
// PURPOSE : Sets the global account's password - with the one-time password
//           during onboarding, or with the current password afterwards. The
//           new password works for every company the account belongs to.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Auth.ChangePassword;

public sealed record ChangePasswordCommand(
    string Email,
    string CurrentPassword,
    string NewPassword) : IRequest<ChangePasswordResponseDto>;
