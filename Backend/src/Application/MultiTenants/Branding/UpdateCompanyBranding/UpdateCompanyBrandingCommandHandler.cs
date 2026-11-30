// =============================================================================
// FILE    : UpdateCompanyBrandingCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Branding -> UpdateCompanyBranding
// PURPOSE : Upserts the current company's branding settings: loads the row
//           (or starts from the defaults), applies the new settings through
//           the entity (normalisation + invariants) and saves it in the
//           current tenant database.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.MultiTenants.Branding;
using MediatR;

namespace Application.MultiTenants.Branding.UpdateCompanyBranding;

public sealed class UpdateCompanyBrandingCommandHandler(
    ICompanyBrandingRepository brandingRepository,
    ITenantRepository tenantRepository,
    ITenantContext tenantContext,
    ITenantUnitOfWork unitOfWork) : IRequestHandler<UpdateCompanyBrandingCommand, CompanyBrandingDto>
{
    public async Task<CompanyBrandingDto> Handle(UpdateCompanyBrandingCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string companyName = await tenantRepository.GetCurrentCompanyNameAsync(tenantContext, cancellationToken);

        CompanyBrandingEntity? existing = await brandingRepository.GetAsync(cancellationToken);
        CompanyBrandingEntity branding = existing ?? CompanyBrandingEntity.CreateDefault();

        branding.UpdateSettings(new CompanyBrandingSettings(
            request.DisplayName,
            request.Tagline,
            request.WelcomeMessage,
            request.PrimaryColor,
            request.SidebarStyle,
            request.CornerRadius,
            request.FontFamily,
            request.Density,
            request.DefaultThemeMode,
            request.SupportEmail,
            request.SupportUrl));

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
