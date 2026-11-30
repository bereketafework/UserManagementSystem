// =============================================================================
// FILE    : ChangePasswordCommand.cs
// LAYER   : Application -> MultiTenants -> Auth -> ChangePassword
// PURPOSE : Changes a user's password using either their one-time password (OTP)
//           or their existing permanent password, in the company identified by
//           its name.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Auth.ChangePassword;

public sealed record ChangePasswordCommand(
    string CompanyName,
    string Email,
    string CurrentPassword,
    string NewPassword) : IRequest<ChangePasswordResponseDto>;
