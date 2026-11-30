// =============================================================================
// FILE    : ICompanyBrandingRepository.cs
// LAYER   : Domain -> MultiTenants -> Branding
// PURPOSE : Repository contract for the (single) CompanyBrandingEntity row of
//           the current tenant database. Never calls SaveChanges;
//           ITenantUnitOfWork controls transactions.
// =============================================================================
namespace Domain.MultiTenants.Branding;

public interface ICompanyBrandingRepository
{
    // The company's branding row, or null when it has never been customized (= defaults).
    Task<CompanyBrandingEntity?> GetAsync(CancellationToken cancellationToken = default);

    Task AddAsync(CompanyBrandingEntity entity, CancellationToken cancellationToken = default);

    Task UpdateAsync(CompanyBrandingEntity entity, CancellationToken cancellationToken = default);

    // Hard delete: removing the row returns the company to the default branding.
    Task DeleteAsync(CompanyBrandingEntity entity, CancellationToken cancellationToken = default);
}
