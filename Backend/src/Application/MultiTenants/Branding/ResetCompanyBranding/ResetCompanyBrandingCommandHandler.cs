// =============================================================================
// FILE    : ResetCompanyBrandingCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Branding -> ResetCompanyBranding
// PURPOSE : Deletes the current company's branding row (hard delete), so the
//           next read returns the defaults with isCustomized = false.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.MultiTenants.Branding;
using MediatR;

namespace Application.MultiTenants.Branding.ResetCompanyBranding;

public sealed class ResetCompanyBrandingCommandHandler(
    ICompanyBrandingRepository brandingRepository,
    ITenantRepository tenantRepository,
    ITenantContext tenantContext,
    ITenantUnitOfWork unitOfWork) : IRequestHandler<ResetCompanyBrandingCommand, CompanyBrandingDto>
{
    public async Task<CompanyBrandingDto> Handle(ResetCompanyBrandingCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string companyName = await tenantRepository.GetCurrentCompanyNameAsync(tenantContext, cancellationToken);

        CompanyBrandingEntity? branding = await brandingRepository.GetAsync(cancellationToken);
        if (branding is null)
        {
            return CompanyBrandingDtoMapper.ToDefaultDto(companyName);
        }

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await brandingRepository.DeleteAsync(branding, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            unitOfWork.DiscardPendingChanges();
            throw;
        }

        return CompanyBrandingDtoMapper.ToDefaultDto(companyName);
    }
}
