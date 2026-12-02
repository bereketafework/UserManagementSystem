// =============================================================================
// FILE    : ResendUserOtpCommandHandler.cs
// LAYER   : Application -> MultiTenants -> User -> ResendUserOtp
// PURPOSE : Sends a new one-time password to a company user whose account has
//           not chosen a password yet.
// SECURITY: Refused (400) once the account has a password: the account may
//           belong to other companies, and resetting it from one company would
//           let that company take the account over everywhere.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Common.Email;
using Application.MultiTenants.Auth;
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.ResendUserOtp;

public sealed class ResendUserOtpCommandHandler(
    IUserRepository userRepository,
    IUserAccountRepository accountRepository,
    ITenantRepository tenantRepository,
    ITenantContext tenantContext,
    ICentralUnitOfWork centralUnitOfWork,
    IOneTimePasswordGenerator otpGenerator,
    IPasswordHasher passwordHasher,
    IEmailSender emailSender) : IRequestHandler<ResendUserOtpCommand, UserDto>
{
    public async Task<UserDto> Handle(ResendUserOtpCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        UserEntity user = await userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new NotFoundException($"User with id '{request.UserId}' was not found.");

        UserAccountEntity account = await accountRepository.GetByIdAsync(user.Id, cancellationToken)
            ?? throw new NotFoundException($"The account of user '{request.UserId}' was not found.");

        TenantEntity tenant = await tenantRepository.GetByIdAsync(tenantContext.TenantId, cancellationToken)
            ?? throw new ForbiddenException("Your company workspace was not found.");

        string oneTimePassword = otpGenerator.Generate();
        account.ReissueOneTimePassword(
            passwordHasher.Hash(oneTimePassword),
            DateTime.UtcNow.AddHours(AuthConstants.OneTimePasswordExpiryHours));

        await centralUnitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await accountRepository.UpdateAsync(account, cancellationToken);
            await centralUnitOfWork.SaveChangesAsync(cancellationToken);

            EmailMessage emailMessage = TenantEmailTemplates.BuildUserInvitationOtpEmail(
                tenant.DisplayName,
                account.Email,
                user.FullName,
                [.. user.Roles.Select(r => r.Name)],
                oneTimePassword,
                AuthConstants.OneTimePasswordExpiryHours);

            await emailSender.SendAsync(emailMessage, cancellationToken);
            await centralUnitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await centralUnitOfWork.RollbackAsync(cancellationToken);
            throw;
        }

        return user.ToDto(account);
    }
}
