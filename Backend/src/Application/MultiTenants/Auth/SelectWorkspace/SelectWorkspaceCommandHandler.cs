// =============================================================================
// FILE    : SelectWorkspaceCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Auth -> SelectWorkspace
// PURPOSE : Re-reads the caller's account and active memberships, then signs
//           in to the requested company. A company the account is not an
//           active member of - or that does not exist - gets the same 403.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.MultiTenants.Auth.Login;
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using MediatR;

namespace Application.MultiTenants.Auth.SelectWorkspace;

public sealed class SelectWorkspaceCommandHandler(
    ICurrentUserAccessor currentUserAccessor,
    IUserAccountRepository accountRepository,
    ITenantMembershipRepository membershipRepository,
    ITenantRepository tenantRepository,
    WorkspaceSessionFactory sessionFactory) : IRequestHandler<SelectWorkspaceCommand, LoginResponseDto>
{
    public async Task<LoginResponseDto> Handle(SelectWorkspaceCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid accountId = currentUserAccessor.GetRequiredUserId();
        UserAccountEntity account = await accountRepository.GetByIdAsync(accountId, cancellationToken)
            ?? throw new UnauthorizedException("Your account was not found.");

        account.EnsureActive();
        if (account.MustChangePassword)
        {
            throw new ForbiddenException("Choose a password before opening a company workspace.");
        }

        IReadOnlyList<WorkspaceMembership> memberships =
            await membershipRepository.ListActiveWorkspacesAsync(accountId, cancellationToken);

        WorkspaceMembership target = memberships
            .FirstOrDefault(m => AuthConstants.SameCompanyName(m.CompanyName, request.CompanyName))
            ?? throw new ForbiddenException(AuthConstants.NoWorkspaceAccessMessage);

        TenantEntity tenant = await tenantRepository.GetByIdAsync(target.TenantId, cancellationToken)
            ?? throw new ForbiddenException(AuthConstants.NoWorkspaceAccessMessage);

        IReadOnlyList<WorkspaceDto> workspaces = [.. memberships.Select(m => new WorkspaceDto(m.CompanyName))];
        return await sessionFactory.SignInAsync(account, tenant, workspaces, cancellationToken);
    }
}
