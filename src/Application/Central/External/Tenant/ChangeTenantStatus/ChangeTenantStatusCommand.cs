// =============================================================================
// FILE    : ChangeTenantStatusCommand.cs  (+ validator + handler)
// LAYER   : Application -> Central -> External -> Tenant -> ChangeTenantStatus
// PURPOSE : Activate / suspend / deactivate a tenant.
// RULES   : - Nothing can move back to Pending (Pending only means "not
//             provisioned yet").
//           - Activating ALWAYS (re)provisions first: creates the database if
//             missing and applies pending migrations. That makes it the retry
//             path for a registration whose provisioning failed.
//           - Suspended / Deactivated tenants are rejected by the tenant
//             middleware (403) and skipped by the outbox and migrations. Their
//             database is kept - nothing is ever dropped here.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using FluentValidation;
using MediatR;

namespace Application.Central.External.Tenant.ChangeTenantStatus;

public sealed record ChangeTenantStatusCommand(Guid TenantId, TenantStatus Status) : IRequest<TenantDto>;

public sealed class ChangeTenantStatusCommandValidator : AbstractValidator<ChangeTenantStatusCommand>
{
    public ChangeTenantStatusCommandValidator()
    {
        RuleFor(x => x.TenantId).NotEmpty();

        RuleFor(x => x.Status)
            .IsInEnum()
            .NotEqual(TenantStatus.Pending).WithMessage("A tenant cannot be moved back to Pending.");
    }
}

public sealed class ChangeTenantStatusCommandHandler(
    ITenantRepository tenantRepository,
    ITenantDatabaseProvisioner databaseProvisioner,
    ICentralUnitOfWork unitOfWork) : IRequestHandler<ChangeTenantStatusCommand, TenantDto>
{
    public async Task<TenantDto> Handle(ChangeTenantStatusCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        TenantEntity tenant = await tenantRepository.GetByIdAsync(request.TenantId, cancellationToken)
            ?? throw new NotFoundException($"Tenant with id '{request.TenantId}' was not found.");

        if (request.Status == TenantStatus.Active)
        {
            // Idempotent; also applies migrations added since the tenant was last active.
            await databaseProvisioner.ProvisionAsync(tenant.TenantId, cancellationToken);
        }

        if (tenant.Status != request.Status)
        {
            tenant.Status = request.Status;
            tenant.LastSyncedAt = DateTime.UtcNow;
            await tenantRepository.UpdateAsync(tenant, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return tenant.ToDto();
    }
}
