// =============================================================================
// FILE    : RegisterUserCommandHandler.cs
// LAYER   : Application -> MultiTenants -> User -> RegisterUser
// PURPOSE : Creates a new user in the current tenant DB with a generated OTP
//           and sends an email identifying the registered tenant and OTP.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Common.Email;
using Application.MultiTenants.Auth;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.RegisterUser;

public sealed class RegisterUserCommandHandler(
    IUserRepository userRepository,
    ITenantRepository tenantRepository,
    ITenantUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IOneTimePasswordGenerator otpGenerator,
    IPasswordHasher passwordHasher,
    IEmailSender emailSender) : IRequestHandler<RegisterUserCommand, UserDto>
{
    public async Task<UserDto> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid tenantId = tenantContext.TenantId;

        string normalizedEmail = UserEntity.NormalizeEmail(request.Email);
        if (await userRepository.ExistsByEmailAsync(normalizedEmail, null, cancellationToken))
        {
            throw new ConflictException($"A user with email '{normalizedEmail}' already exists in this company.");
        }

        TenantEntity tenant = await tenantRepository.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new ForbiddenException("Your company workspace was not found.");

        string oneTimePassword = otpGenerator.Generate();
        string otpHash = passwordHasher.Hash(oneTimePassword);
        DateTime expiresAt = DateTime.UtcNow.AddHours(AuthConstants.OneTimePasswordExpiryHours);

        var user = UserEntity.Create(
            normalizedEmail,
            request.FullName,
            request.Role,
            otpHash,
            expiresAt);

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await userRepository.AddAsync(user, cancellationToken);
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
