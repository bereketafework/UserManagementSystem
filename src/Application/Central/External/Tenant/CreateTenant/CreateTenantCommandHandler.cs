// =============================================================================
// FILE    : CreateTenantCommandHandler.cs
// LAYER   : Application -> Central -> External -> Tenant -> CreateTenant
// PURPOSE : Executes CreateTenantCommand: saves TenantEntity to the CENTRAL DB
//           inside a transaction.
// WHY     : Shows the standard CENTRAL write flow:
//             Begin -> repository.Add -> SaveChanges -> Commit (Rollback on error)
//           using ICentralUnitOfWork (not the tenant one).
// NOTE    : Primary-constructor DI = HST coding standard.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using MediatR;

namespace Application.Central.External.Tenant.CreateTenant;

public sealed class CreateTenantCommandHandler(
    ITenantRepository tenantRepository,
    ICentralUnitOfWork unitOfWork) : IRequestHandler<CreateTenantCommand, Guid>
{
    public async Task<Guid> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        TenantEntity? existing = await tenantRepository.GetByIdAsync(request.TenantId, cancellationToken);
        if (existing is not null)
        {
            return existing.TenantId;
        }

        var entity = new TenantEntity
        {
            TenantId = request.TenantId,
            Identifier = request.Identifier,
            Name = request.Name,
            TimeZone = request.TimeZone,
            DefaultLocale = request.DefaultLocale,
            Status = request.Status,
            SharedDatabaseServer = request.SharedDatabaseServer,
            SharedFileServer = request.SharedFileServer,
            AiMode = request.AiMode.ToString(),
            DbHostHash = request.DbHostHash,
            DbPortHash = request.DbPortHash,
            DbUsernameHash = request.DbUsernameHash,
            DbPasswordHash = request.DbPasswordHash,
            LastSyncedAt = request.CreatedAt,
        };

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await tenantRepository.AddAsync(entity, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            throw;
        }

        return entity.TenantId;
    }
}
