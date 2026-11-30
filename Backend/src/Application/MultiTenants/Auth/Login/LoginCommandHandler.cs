// =============================================================================
// FILE    : LoginCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Auth -> Login
// PURPOSE : Finds the company by name, then verifies the user's password or OTP
//           inside that company's database.
//           If the user still has MustChangePassword = true, issues a short-lived
//           password-reset token instead of a full access token.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.Auth.Login;

public sealed class LoginCommandHandler(
    IUserRepository userRepository,
    ITenantRepository tenantRepository,
    ITenantContextResolver tenantContextResolver,
    ITenantUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator) : IRequestHandler<LoginCommand, LoginResponseDto>
{
    public async Task<LoginResponseDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        TenantEntity tenant = await CompanyWorkspace.ActivateAsync(
            tenantRepository, tenantContextResolver, request.CompanyName, cancellationToken);
        Guid tenantId = tenant.TenantId;

        string normalizedEmail = UserEntity.NormalizeEmail(request.Email);
        UserEntity user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken)
            ?? throw new UnauthorizedException(CompanyWorkspace.InvalidCredentialsMessage);

        user.EnsureActive();

        DateTime utcNow = DateTime.UtcNow;

        if (user.MustChangePassword)
        {
            if (string.IsNullOrWhiteSpace(user.OneTimePasswordHash)
                || !passwordHasher.Verify(request.Password, user.OneTimePasswordHash))
            {
                throw new UnauthorizedException("Invalid email or one-time password.");
            }

            if (user.IsOneTimePasswordExpired(utcNow))
            {
                throw new UnauthorizedException("Your one-time password has expired. Please contact your company administrator.");
            }

            JwtTokenResult resetToken = jwtTokenGenerator.GeneratePasswordResetToken(user.Id, tenantId, user.Email);
            return new LoginResponseDto(
                resetToken.AccessToken,
                resetToken.ExpiresAt,
                RequiresPasswordChange: true,
                user.Id,
                tenant.DisplayName,
                user.Email,
                user.FullName,
                user.Role,
                "Choose a new password to finish setting up your account.");
        }

        if (string.IsNullOrWhiteSpace(user.PasswordHash)
            || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException(CompanyWorkspace.InvalidCredentialsMessage);
        }

        user.RecordLogin(utcNow);
        await userRepository.UpdateAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        JwtTokenResult accessToken = jwtTokenGenerator.GenerateAccessToken(user.Id, tenantId, user.Email, user.Role);
        return new LoginResponseDto(
            accessToken.AccessToken,
            accessToken.ExpiresAt,
            RequiresPasswordChange: false,
            user.Id,
            tenant.DisplayName,
            user.Email,
            user.FullName,
            user.Role,
            "Login successful.");
    }
}
