// =============================================================================
// FILE    : RegisterTenantCommandHandler.cs
// LAYER   : Application -> Central -> External -> Tenant -> RegisterTenant
// PURPOSE : Registers a tenant in three steps:
//             1. save it as PENDING in the central DB (unique display name,
//                identifier from a DB sequence, database name = prefix + id)
//             2. provision its database (CREATE DATABASE + tenant migrations)
//             3. mark it ACTIVE
// WHY     : CREATE DATABASE cannot run inside a transaction, so the steps are
//           separate commits. If step 2 fails the tenant stays Pending and the
//           error is returned; retry with PATCH .../status {"status":"Active"},
//           which provisions again (idempotent) before activating.
//           Only Active tenants can use tenant endpoints, so a half-created
//           tenant is never served.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using MediatR;

namespace Application.Central.External.Tenant.RegisterTenant;

public sealed class RegisterTenantCommandHandler(
    ITenantRepository tenantRepository,
    ITenantDatabaseProvisioner databaseProvisioner,
    ICentralUnitOfWork unitOfWork) : IRequestHandler<RegisterTenantCommand, TenantDto>
{
    private const string DefaultTimeZone = "UTC";
    private const string DefaultLocale = "en-US";

    public async Task<TenantDto> Handle(RegisterTenantCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string displayName = request.DisplayName.Trim();
        if (await tenantRepository.ExistsByDisplayNameAsync(displayName, cancellationToken))
        {
            throw new ConflictException($"A tenant named '{displayName}' already exists.");
        }

        int identifier = await tenantRepository.NextIdentifierAsync(cancellationToken);

        var tenant = new TenantEntity
        {
            TenantId = Guid.CreateVersion7(),
            Identifier = identifier,
            DisplayName = displayName,
            Name = databaseProvisioner.BuildDatabaseName(identifier),
            TimeZone = string.IsNullOrWhiteSpace(request.TimeZone) ? DefaultTimeZone : request.TimeZone.Trim(),
            DefaultLocale = string.IsNullOrWhiteSpace(request.DefaultLocale) ? DefaultLocale : request.DefaultLocale.Trim(),
            Status = TenantStatus.Pending,
            SharedDatabaseServer = true,
            LastSyncedAt = DateTime.UtcNow,
        };

        // 1. Pending row (must be committed: the provisioner reads it back).
        await tenantRepository.AddAsync(tenant, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 2. Database + migrations.
        await databaseProvisioner.ProvisionAsync(tenant.TenantId, cancellationToken);

        // 3. Ready to serve.
        tenant.Status = TenantStatus.Active;
        tenant.LastSyncedAt = DateTime.UtcNow;
        await tenantRepository.UpdateAsync(tenant, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return tenant.ToDto();
    }
}
