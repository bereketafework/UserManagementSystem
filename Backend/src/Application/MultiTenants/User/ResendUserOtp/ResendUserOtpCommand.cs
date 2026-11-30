// =============================================================================
// FILE    : ResendUserOtpCommand.cs
// LAYER   : Application -> MultiTenants -> User -> ResendUserOtp
// PURPOSE : Generates a fresh one-time password and re-sends the onboarding
//           email for a user inside the current tenant database.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.User.ResendUserOtp;

public sealed record ResendUserOtpCommand(Guid UserId) : IRequest<UserDto>;
