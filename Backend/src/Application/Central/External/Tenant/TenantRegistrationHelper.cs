// =============================================================================
// FILE    : TenantRegistrationHelper.cs
// LAYER   : Application -> Central -> External -> Tenant
// PURPOSE : Shared helper to validate uniqueness and persist a Pending tenant
//           entity before provisioning its database.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;

namespace Application.Central.External.Tenant;

internal static class TenantRegistrationHelper
{
    private const string DefaultLocale = "en-US";

    public static async Task<TenantEntity> CreatePendingTenantAsync(
        string companyName,
        string? companyEmail,
        string? defaultLocale,
        ITenantRepository tenantRepository,
        ITenantDatabaseProvisioner databaseProvisioner,
        ICentralUnitOfWork unitOfWork,
        CancellationToken cancellationToken)
    {
        string displayName = companyName.Trim();
        if (await tenantRepository.ExistsByDisplayNameAsync(displayName, cancellationToken))
        {
            throw new ConflictException($"A tenant named '{displayName}' already exists.");
        }

        string databaseName = databaseProvisioner.BuildDatabaseName(displayName);
        if (await tenantRepository.ExistsByDatabaseNameAsync(databaseName, cancellationToken))
        {
            throw new ConflictException($"A tenant database named '{databaseName}' already exists.");
        }

        int identifier = await tenantRepository.NextIdentifierAsync(cancellationToken);

        var tenant = new TenantEntity
        {
            TenantId = Guid.CreateVersion7(),
            Identifier = identifier,
            DisplayName = displayName,
            Name = databaseName,
            CompanyEmail = string.IsNullOrWhiteSpace(companyEmail) ? null : UserAccountEntity.NormalizeEmail(companyEmail),
            DefaultLocale = string.IsNullOrWhiteSpace(defaultLocale) ? DefaultLocale : defaultLocale.Trim(),
            Status = TenantStatus.Pending,
            SharedDatabaseServer = true,
            LastSyncedAt = DateTime.UtcNow,
        };

        await tenantRepository.AddAsync(tenant, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return tenant;
    }
}
