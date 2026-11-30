// =============================================================================
// FILE    : RegisterCompanyCommandHandler.cs
// LAYER   : Application -> Central -> External -> Tenant -> RegisterCompany
// PURPOSE : Publicly registers a company (tenant), creates <CompanyName>Db,
//           creates the initial company Admin user with a one-time password,
//           sends the OTP email, and activates the tenant.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Common.Email;
using Application.MultiTenants.Auth;
using Domain.Central.External.Tenant;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.Central.External.Tenant.RegisterCompany;

public sealed class RegisterCompanyCommandHandler(
    ITenantRepository tenantRepository,
    ITenantDatabaseProvisioner databaseProvisioner,
    ICentralUnitOfWork centralUnitOfWork,
    ITenantExecutionContext tenantExecutionContext,
    IUserRepository userRepository,
    ITenantUnitOfWork tenantUnitOfWork,
    IOneTimePasswordGenerator otpGenerator,
    IPasswordHasher passwordHasher,
    IEmailSender emailSender) : IRequestHandler<RegisterCompanyCommand, RegisterCompanyResponseDto>
{
    public async Task<RegisterCompanyResponseDto> Handle(RegisterCompanyCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string normalizedEmail = UserEntity.NormalizeEmail(request.CompanyEmail);
        TenantEntity tenant = await TenantRegistrationHelper.CreatePendingTenantAsync(
            request.CompanyName,
            normalizedEmail,
            request.DefaultLocale,
            tenantRepository,
            databaseProvisioner,
            centralUnitOfWork,
            cancellationToken);

        string adminFullName = string.IsNullOrWhiteSpace(request.AdminFullName)
            ? $"{tenant.DisplayName} Admin"
            : request.AdminFullName.Trim();

        string oneTimePassword = otpGenerator.Generate();
        string otpHash = passwordHasher.Hash(oneTimePassword);
        DateTime expiresAt = DateTime.UtcNow.AddHours(AuthConstants.OneTimePasswordExpiryHours);

        try
        {
            await databaseProvisioner.ProvisionAsync(tenant.TenantId, cancellationToken);

            await tenantExecutionContext.ExecuteInTenantAsync(
                tenant.TenantId,
                async ct =>
                {
                    var adminUser = UserEntity.Create(
                        normalizedEmail,
                        adminFullName,
                        UserRole.Admin,
                        otpHash,
                        expiresAt);

                    await tenantUnitOfWork.BeginTransactionAsync(ct);
                    try
                    {
                        await userRepository.AddAsync(adminUser, ct);
                        await tenantUnitOfWork.SaveChangesAsync(ct);
                        await tenantUnitOfWork.CommitAsync(ct);
                    }
                    catch
                    {
                        await tenantUnitOfWork.RollbackAsync(ct);
                        tenantUnitOfWork.DiscardPendingChanges();
                        throw;
                    }
                },
                cancellationToken);

            EmailMessage emailMessage = TenantEmailTemplates.BuildCompanyRegistrationOtpEmail(
                tenant.DisplayName,
                normalizedEmail,
                adminFullName,
                oneTimePassword,
                AuthConstants.OneTimePasswordExpiryHours);

            await emailSender.SendAsync(emailMessage, cancellationToken);

            tenant.Status = TenantStatus.Active;
            tenant.LastSyncedAt = DateTime.UtcNow;
            await tenantRepository.UpdateAsync(tenant, cancellationToken);
            await centralUnitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await CleanupFailedRegistrationAsync(tenant);
            throw;
        }

        return new RegisterCompanyResponseDto(
            tenant.DisplayName,
            normalizedEmail,
            "Company registered successfully. A one-time password has been sent to the company email.");
    }

    private async Task CleanupFailedRegistrationAsync(TenantEntity tenant)
    {
        try
        {
            await databaseProvisioner.DeprovisionAsync(tenant.TenantId, CancellationToken.None);
        }
        catch
        {
            // Best-effort cleanup so the primary failure propagates cleanly.
        }

        try
        {
            await tenantRepository.DeleteAsync(tenant, CancellationToken.None);
            await centralUnitOfWork.SaveChangesAsync(CancellationToken.None);
        }
        catch
        {
            // Best-effort cleanup so the primary failure propagates cleanly.
        }
    }
}
