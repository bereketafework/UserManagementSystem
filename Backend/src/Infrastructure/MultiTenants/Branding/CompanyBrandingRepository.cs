// =============================================================================
// FILE    : CompanyBrandingRepository.cs
// LAYER   : Infrastructure -> MultiTenants -> Branding
// PURPOSE : EF Core implementation of ICompanyBrandingRepository in the
//           tenant DB. The row is loaded tracked, so an update writes only the
//           columns that changed (the logo bytes are not re-sent when only a
//           colour changes).
// =============================================================================
using Domain.MultiTenants.Branding;
using Infrastructure.MultiTenants.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.MultiTenants.Branding;

public sealed class CompanyBrandingRepository(TenantUnitOfWork unitOfWork) : ICompanyBrandingRepository
{
    private DbSet<CompanyBrandingEntity> Brandings => unitOfWork.DbContext.Set<CompanyBrandingEntity>();

    public Task<CompanyBrandingEntity?> GetAsync(CancellationToken cancellationToken = default)
    {
        return Brandings.FirstOrDefaultAsync(b => b.Id == CompanyBrandingEntity.SingletonId, cancellationToken);
    }

    public async Task AddAsync(CompanyBrandingEntity entity, CancellationToken cancellationToken = default)
    {
        await Brandings.AddAsync(entity, cancellationToken);
    }

    public Task UpdateAsync(CompanyBrandingEntity entity, CancellationToken cancellationToken = default)
    {
        // Tracked rows are saved through change tracking (changed columns only);
        // a detached instance is attached and saved as a whole.
        if (unitOfWork.DbContext.Entry(entity).State == EntityState.Detached)
        {
            Brandings.Update(entity);
        }

        return Task.CompletedTask;
    }

    public Task DeleteAsync(CompanyBrandingEntity entity, CancellationToken cancellationToken = default)
    {
        Brandings.Remove(entity);
        return Task.CompletedTask;
    }
}
