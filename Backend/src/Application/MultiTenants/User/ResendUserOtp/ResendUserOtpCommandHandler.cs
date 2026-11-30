// =============================================================================
// FILE    : ResendUserOtpCommandHandler.cs
// LAYER   : Application -> MultiTenants -> User -> ResendUserOtp
// PURPOSE : Issues a new one-time password for an active user and emails it
//           along with the registered tenant details.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Common.Email;
using Application.MultiTenants.Auth;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.ResendUserOtp;

public sealed class ResendUserOtpCommandHandler(
    IUserRepository userRepository,
    ITenantRepository tenantRepository,
    ITenantUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IOneTimePasswordGenerator otpGenerator,
    IPasswordHasher passwordHasher,
    IEmailSender emailSender) : IRequestHandler<ResendUserOtpCommand, UserDto>
{
    public async Task<UserDto> Handle(ResendUserOtpCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid tenantId = tenantContext.TenantId;

        UserEntity user = await userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new NotFoundException($"User with id '{request.UserId}' was not found.");

        TenantEntity tenant = await tenantRepository.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new ForbiddenException("Your company workspace was not found.");

        string oneTimePassword = otpGenerator.Generate();
        string otpHash = passwordHasher.Hash(oneTimePassword);
        DateTime expiresAt = DateTime.UtcNow.AddHours(AuthConstants.OneTimePasswordExpiryHours);

        user.IssueOneTimePassword(otpHash, expiresAt);

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await userRepository.UpdateAsync(user, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            EmailMessage emailMessage = TenantEmailTemplates.BuildUserRegistrationOtpEmail(
                tenant.DisplayName,
                user.Email,
                user.FullName,
                user.Role,
                oneTimePassword,
                AuthConstants.OneTimePasswordExpiryHours);

            await emailSender.SendAsync(emailMessage, cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            unitOfWork.DiscardPendingChanges();
            throw;
        }

        return user.ToDto();
    }
}
