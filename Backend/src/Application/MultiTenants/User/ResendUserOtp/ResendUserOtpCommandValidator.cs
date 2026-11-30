// =============================================================================
// FILE    : ResendUserOtpCommandValidator.cs
// LAYER   : Application -> MultiTenants -> User -> ResendUserOtp
// PURPOSE : Validates ResendUserOtpCommand input.
// =============================================================================
using FluentValidation;

namespace Application.MultiTenants.User.ResendUserOtp;

public sealed class ResendUserOtpCommandValidator : AbstractValidator<ResendUserOtpCommand>
{
    public ResendUserOtpCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
    }
}
