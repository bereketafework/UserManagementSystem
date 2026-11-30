// =============================================================================
// FILE    : ChangePasswordCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Auth -> ChangePassword
// PURPOSE : Finds the company by name, validates the user's OTP or current
//           password and stores the new permanent password in that company's DB.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.Auth.ChangePassword;

public sealed class ChangePasswordCommandHandler(
    IUserRepository userRepository,
    ITenantRepository tenantRepository,
    ITenantContextResolver tenantContextResolver,
    ITenantUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher) : IRequestHandler<ChangePasswordCommand, ChangePasswordResponseDto>
{
    public async Task<ChangePasswordResponseDto> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await CompanyWorkspace.ActivateAsync(
            tenantRepository, tenantContextResolver, request.CompanyName, cancellationToken);

        string normalizedEmail = UserEntity.NormalizeEmail(request.Email);
        UserEntity user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken)
            ?? throw new UnauthorizedException(CompanyWorkspace.InvalidCredentialsMessage);

        user.EnsureActive();

        DateTime utcNow = DateTime.UtcNow;
        string newHash = passwordHasher.Hash(request.NewPassword);

        if (user.MustChangePassword)
        {
            if (string.IsNullOrWhiteSpace(user.OneTimePasswordHash)
                || !passwordHasher.Verify(request.CurrentPassword, user.OneTimePasswordHash))
            {
                throw new UnauthorizedException("Invalid email or one-time password.");
            }

            if (user.IsOneTimePasswordExpired(utcNow))
            {
                throw new BadRequestException("Your one-time password has expired. Please request a new one from your company administrator.");
            }

            user.CompletePasswordSetupWithOtp(newHash, utcNow);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(user.PasswordHash)
                || !passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
            {
                throw new UnauthorizedException("Invalid email or current password.");
            }

            user.ChangePassword(newHash, utcNow);
        }

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await userRepository.UpdateAsync(user, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            unitOfWork.DiscardPendingChanges();
            throw;
        }

        return new ChangePasswordResponseDto(
            user.Email,
            "Password changed successfully. You can now log in with your new password.");
    }
}
