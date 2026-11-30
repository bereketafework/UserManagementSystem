// =============================================================================
// FILE    : RemoveCompanyLogoCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Branding -> RemoveCompanyLogo
// PURPOSE : Clears the logo of the current company's branding row. Nothing is
//           written when there is no row or no logo (the response is the same).
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.MultiTenants.Branding;
using MediatR;

namespace Application.MultiTenants.Branding.RemoveCompanyLogo;

public sealed class RemoveCompanyLogoCommandHandler(
    ICompanyBrandingRepository brandingRepository,
    ITenantRepository tenantRepository,
    ITenantContext tenantContext,
    ITenantUnitOfWork unitOfWork) : IRequestHandler<RemoveCompanyLogoCommand, CompanyBrandingDto>
{
    public async Task<CompanyBrandingDto> Handle(RemoveCompanyLogoCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string companyName = await tenantRepository.GetCurrentCompanyNameAsync(tenantContext, cancellationToken);

        CompanyBrandingEntity? branding = await brandingRepository.GetAsync(cancellationToken);
        if (branding is not { HasLogo: true })
        {
            return branding.ToDto(companyName);
        }

        branding.RemoveLogo();

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await brandingRepository.UpdateAsync(branding, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            unitOfWork.DiscardPendingChanges();
            throw;
        }

        return branding.ToDto(companyName);
    }
}
