// =============================================================================
// FILE    : ChangePasswordCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Auth -> ChangePassword
// PURPOSE : Verifies the one-time or current password of the global account
//           (central DB) and stores the new password.
// SECURITY: Unknown email and a wrong password fail with the same 401 message.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.Account;
using Domain.Common.Exceptions;
using MediatR;

namespace Application.MultiTenants.Auth.ChangePassword;

public sealed class ChangePasswordCommandHandler(
    IUserAccountRepository accountRepository,
    ICentralUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher) : IRequestHandler<ChangePasswordCommand, ChangePasswordResponseDto>
{
    public async Task<ChangePasswordResponseDto> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        UserAccountEntity account = await accountRepository.GetByEmailAsync(request.Email, cancellationToken)
            ?? throw new UnauthorizedException(AuthConstants.InvalidCredentialsMessage);

        DateTime utcNow = DateTime.UtcNow;

        if (account.MustChangePassword)
        {
            if (string.IsNullOrWhiteSpace(account.OneTimePasswordHash)
                || !passwordHasher.Verify(request.CurrentPassword, account.OneTimePasswordHash))
            {
                throw new UnauthorizedException(AuthConstants.InvalidCredentialsMessage);
            }

            if (account.IsOneTimePasswordExpired(utcNow))
            {
                throw new BadRequestException(
                    "Your one-time password has expired. Ask a company administrator to send a new one.");
            }

            account.CompletePasswordSetupWithOtp(passwordHasher.Hash(request.NewPassword), utcNow);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(account.PasswordHash)
                || !passwordHasher.Verify(request.CurrentPassword, account.PasswordHash))
            {
                throw new UnauthorizedException(AuthConstants.InvalidCredentialsMessage);
            }

            account.ChangePassword(passwordHasher.Hash(request.NewPassword), utcNow);
        }

        await accountRepository.UpdateAsync(account, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ChangePasswordResponseDto(
            account.Email,
            "Password changed successfully. You can now sign in with your new password.");
    }
}
