// =============================================================================
// FILE    : UploadCompanyLogoCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Branding -> UploadCompanyLogo
// PURPOSE : Stores the logo bytes + content type on the current company's
//           branding row, creating the row (with default settings) when the
//           company has never customized its branding.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.MultiTenants.Branding;
using MediatR;

namespace Application.MultiTenants.Branding.UploadCompanyLogo;

public sealed class UploadCompanyLogoCommandHandler(
    ICompanyBrandingRepository brandingRepository,
    ITenantRepository tenantRepository,
    ITenantContext tenantContext,
    ITenantUnitOfWork unitOfWork) : IRequestHandler<UploadCompanyLogoCommand, CompanyBrandingDto>
{
    public async Task<CompanyBrandingDto> Handle(UploadCompanyLogoCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string companyName = await tenantRepository.GetCurrentCompanyNameAsync(tenantContext, cancellationToken);

        CompanyBrandingEntity? existing = await brandingRepository.GetAsync(cancellationToken);
        CompanyBrandingEntity branding = existing ?? CompanyBrandingEntity.CreateDefault();

        branding.SetLogo(request.Content, request.ContentType ?? string.Empty);

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            if (existing is null)
            {
                await brandingRepository.AddAsync(branding, cancellationToken);
            }
            else
            {
                await brandingRepository.UpdateAsync(branding, cancellationToken);
            }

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
