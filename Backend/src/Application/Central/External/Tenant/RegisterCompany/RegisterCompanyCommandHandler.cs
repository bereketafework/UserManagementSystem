// =============================================================================
// FILE    : RegisterCompanyCommandHandler.cs
// LAYER   : Application -> Central -> External -> Tenant -> RegisterCompany
// PURPOSE : Publicly registers a company (tenant):
//             1. Pending tenant row + its own database (the tenant migration
//                seeds the system roles)
//             2. Global account for the company email - reused when the person
//                already has one (they are registering ANOTHER company)
//             3. Membership + subscriptions to the chosen products (central)
//             4. Company user with the Administrator role (tenant)
//             5. Email: one-time password for a new account, "sign in with your
//                existing password" otherwise; then the tenant becomes Active
//           Any failure removes the tenant, its database and a newly created
//           account again.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Common.Email;
using Application.MultiTenants.Auth;
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Domain.Central.Subscription;
using Domain.Common.Access;
using Domain.MultiTenants.Role;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.Central.External.Tenant.RegisterCompany;

public sealed class RegisterCompanyCommandHandler(
    ITenantRepository tenantRepository,
    ITenantDatabaseProvisioner databaseProvisioner,
    ICentralUnitOfWork centralUnitOfWork,
    ITenantExecutionContext tenantExecutionContext,
    IUserAccountRepository accountRepository,
    ITenantMembershipRepository membershipRepository,
    ITenantSubscriptionRepository subscriptionRepository,
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    ITenantUnitOfWork tenantUnitOfWork,
    IOneTimePasswordGenerator otpGenerator,
    IPasswordHasher passwordHasher,
    IEmailSender emailSender) : IRequestHandler<RegisterCompanyCommand, RegisterCompanyResponseDto>
{
    public async Task<RegisterCompanyResponseDto> Handle(RegisterCompanyCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string normalizedEmail = UserAccountEntity.NormalizeEmail(request.CompanyEmail);
        string[] products = [.. (request.Products ?? []).Select(ProductCatalog.NormalizeCode).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

        TenantEntity tenant = await TenantRegistrationHelper.CreatePendingTenantAsync(
            request.CompanyName,
            normalizedEmail,
            request.DefaultLocale,
            tenantRepository,
            databaseProvisioner,
            centralUnitOfWork,
            cancellationToken);

        UserAccountEntity? account = await accountRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        bool isNewAccount = account is null;

        string adminFullName = !string.IsNullOrWhiteSpace(request.AdminFullName)
            ? request.AdminFullName.Trim()
            : account?.FullName ?? $"{tenant.DisplayName} Admin";

        // A new account - or one that never finished setup - gets a (fresh) one-time password.
        string? oneTimePassword = null;
        if (account is null || account.MustChangePassword)
        {
            oneTimePassword = otpGenerator.Generate();
            string otpHash = passwordHasher.Hash(oneTimePassword);
            DateTime expiresAt = DateTime.UtcNow.AddHours(AuthConstants.OneTimePasswordExpiryHours);

            if (account is null)
            {
                account = UserAccountEntity.Create(normalizedEmail, adminFullName, otpHash, expiresAt);
            }
            else
            {
                account.ReissueOneTimePassword(otpHash, expiresAt);
            }
        }

        try
        {
            await databaseProvisioner.ProvisionAsync(tenant.TenantId, cancellationToken);

            await SaveCentralRecordsAsync(tenant, account, isNewAccount, products, cancellationToken);
            await CreateAdministratorAsync(tenant.TenantId, account, adminFullName, cancellationToken);

            EmailMessage emailMessage = oneTimePassword is null
                ? TenantEmailTemplates.BuildCompanyRegisteredForExistingAccountEmail(tenant.DisplayName, normalizedEmail, adminFullName)
                : TenantEmailTemplates.BuildCompanyRegistrationOtpEmail(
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
            await CleanupFailedRegistrationAsync(tenant, isNewAccount ? account : null);
            throw;
        }

        return new RegisterCompanyResponseDto(
            tenant.DisplayName,
            normalizedEmail,
            products,
            "Company registered successfully. Sign-in instructions have been sent to the company email.");
    }

    private async Task SaveCentralRecordsAsync(
        TenantEntity tenant,
        UserAccountEntity account,
        bool isNewAccount,
        IReadOnlyList<string> products,
        CancellationToken cancellationToken)
    {
        if (isNewAccount)
        {
            await accountRepository.AddAsync(account, cancellationToken);
        }
        else
        {
            await accountRepository.UpdateAsync(account, cancellationToken);
        }

        await membershipRepository.AddAsync(TenantMembershipEntity.Create(account.Id, tenant.TenantId), cancellationToken);

        DateTime utcNow = DateTime.UtcNow;
        foreach (string product in products)
        {
            await subscriptionRepository.AddAsync(
                TenantSubscriptionEntity.Create(tenant.TenantId, product, utcNow, expiresAt: null),
                cancellationToken);
        }

        await centralUnitOfWork.SaveChangesAsync(cancellationToken);
    }

    private Task CreateAdministratorAsync(
        Guid tenantId,
        UserAccountEntity account,
        string adminFullName,
        CancellationToken cancellationToken)
    {
        return tenantExecutionContext.ExecuteInTenantAsync(
            tenantId,
            async ct =>
            {
                RoleEntity administrator = await roleRepository.GetByIdAsync(SystemRoles.AdministratorId, ct)
                    ?? throw new InvalidOperationException("The Administrator system role is missing from the tenant database.");

                var adminUser = UserEntity.Create(account.Id, account.Email, adminFullName, [administrator]);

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
    }

    private async Task CleanupFailedRegistrationAsync(TenantEntity tenant, UserAccountEntity? newAccount)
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
            // Memberships and subscriptions of the tenant are removed by cascade.
            await tenantRepository.DeleteAsync(tenant, CancellationToken.None);
            if (newAccount is not null)
            {
                await accountRepository.DeleteAsync(newAccount, CancellationToken.None);
            }

            await centralUnitOfWork.SaveChangesAsync(CancellationToken.None);
        }
        catch
        {
            // Best-effort cleanup so the primary failure propagates cleanly.
        }
    }
}
