// =============================================================================
// FILE    : CompanyWorkspace.cs
// LAYER   : Application -> MultiTenants -> Auth
// PURPOSE : Public sign-in endpoints identify the tenant by COMPANY NAME, never
//           by tenant id. This finds the active tenant for the name and makes it
//           the current tenant so the user repository opens that company's DB.
// SECURITY: An unknown or inactive company fails exactly like a wrong password,
//           so the endpoints cannot be used to discover company names.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;

namespace Application.MultiTenants.Auth;

internal static class CompanyWorkspace
{
    public const string InvalidCredentialsMessage = "Invalid company name, email or password.";

    public static async Task<TenantEntity> ActivateAsync(
        ITenantRepository tenantRepository,
        ITenantContextResolver tenantContextResolver,
        string companyName,
        CancellationToken cancellationToken)
    {
        TenantEntity? tenant = await tenantRepository.GetByDisplayNameAsync(companyName.Trim(), cancellationToken);
        if (tenant is null || tenant.Status != TenantStatus.Active)
        {
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        tenantContextResolver.ActivateTenant(tenant);
        return tenant;
    }
}
