// =============================================================================
// FILE    : WorkspaceSessionFactory.cs
// LAYER   : Application -> MultiTenants -> Auth
// PURPOSE : Signs a verified account in to ONE company: opens that company's
//           database, checks the person is still an active member there,
//           records the visit, evaluates their access and mints the access
//           token. Shared by login and by workspace selection / switching.
// CALLER  : must already have checked that the account has an active
//           membership in `tenant` (the workspaces list comes from there).
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.MultiTenants.Access;
using Application.MultiTenants.Auth.Login;
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;

namespace Application.MultiTenants.Auth;

public sealed class WorkspaceSessionFactory(
    ITenantContextResolver tenantContextResolver,
    IUserRepository userRepository,
    ITenantUnitOfWork tenantUnitOfWork,
    IAccessControlService accessControl,
    IJwtTokenGenerator jwtTokenGenerator)
{
    public async Task<LoginResponseDto> SignInAsync(
        UserAccountEntity account,
        TenantEntity tenant,
        IReadOnlyList<WorkspaceDto> workspaces,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(tenant);

        if (tenant.Status != TenantStatus.Active)
        {
            throw new ForbiddenException(AuthConstants.NoWorkspaceAccessMessage);
        }

        tenantContextResolver.ActivateTenant(tenant);

        // The tenant database is the authority; the central membership is only an index.
        UserEntity user = await userRepository.GetByIdAsync(account.Id, cancellationToken)
            ?? throw new ForbiddenException(AuthConstants.NoWorkspaceAccessMessage);

        if (!user.IsActive)
        {
            throw new ForbiddenException($"Your access to {tenant.DisplayName} has been deactivated.");
        }

        user.RecordLogin(DateTime.UtcNow);
        await userRepository.UpdateAsync(user, cancellationToken);
        await tenantUnitOfWork.SaveChangesAsync(cancellationToken);

        AccessSnapshot access = await accessControl.GetAccessAsync(user.Id, cancellationToken);
        IReadOnlyList<string> products = access.SortedProducts();
        IReadOnlyList<string> permissions = access.SortedPermissions();

        JwtTokenResult token = jwtTokenGenerator.GenerateAccessToken(
            new AccessTokenClaims(user.Id, tenant.TenantId, account.Email, products, permissions));

        return new LoginResponseDto(
            token.AccessToken,
            token.ExpiresAt,
            RequiresPasswordChange: false,
            RequiresWorkspaceSelection: false,
            user.Id,
            tenant.DisplayName,
            account.Email,
            user.FullName,
            workspaces,
            access.Roles,
            products,
            permissions,
            "Login successful.");
    }
}
