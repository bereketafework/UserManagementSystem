// =============================================================================
// FILE    : LoginCommandHandler.cs
// LAYER   : Application -> MultiTenants -> Auth -> Login
// PURPOSE : 1. Verifies the global account (central DB). An account that still
//              has a one-time password gets a password-reset token.
//           2. Lists the account's active companies.
//           3. Picks the company (requested name, or the only one) and signs in
//              there - or asks the client to choose (workspace-selection token).
// SECURITY: Unknown email, wrong password and a company the account cannot use
//           all fail with the same 401 message.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using MediatR;

namespace Application.MultiTenants.Auth.Login;

public sealed class LoginCommandHandler(
    IUserAccountRepository accountRepository,
    ITenantMembershipRepository membershipRepository,
    ITenantRepository tenantRepository,
    ICentralUnitOfWork centralUnitOfWork,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator,
    WorkspaceSessionFactory sessionFactory) : IRequestHandler<LoginCommand, LoginResponseDto>
{
    public async Task<LoginResponseDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        UserAccountEntity account = await accountRepository.GetByEmailAsync(request.Email, cancellationToken)
            ?? throw new UnauthorizedException(AuthConstants.InvalidCredentialsMessage);

        DateTime utcNow = DateTime.UtcNow;

        if (account.MustChangePassword)
        {
            return IssuePasswordResetToken(account, request.Password, utcNow);
        }

        if (string.IsNullOrWhiteSpace(account.PasswordHash)
            || !passwordHasher.Verify(request.Password, account.PasswordHash))
        {
            throw new UnauthorizedException(AuthConstants.InvalidCredentialsMessage);
        }

        account.EnsureActive();

        IReadOnlyList<WorkspaceMembership> memberships =
            await membershipRepository.ListActiveWorkspacesAsync(account.Id, cancellationToken);
        IReadOnlyList<WorkspaceDto> workspaces = [.. memberships.Select(m => new WorkspaceDto(m.CompanyName))];

        WorkspaceMembership? target;
        if (!string.IsNullOrWhiteSpace(request.CompanyName))
        {
            target = memberships.FirstOrDefault(m => AuthConstants.SameCompanyName(m.CompanyName, request.CompanyName))
                ?? throw new UnauthorizedException(AuthConstants.InvalidCredentialsMessage);
        }
        else if (memberships.Count == 0)
        {
            throw new ForbiddenException("Your account is not a member of any active company workspace.");
        }
        else if (memberships.Count == 1)
        {
            target = memberships[0];
        }
        else
        {
            target = null;
        }

        account.RecordLogin(utcNow);
        await accountRepository.UpdateAsync(account, cancellationToken);
        await centralUnitOfWork.SaveChangesAsync(cancellationToken);

        if (target is null)
        {
            return RequireWorkspaceSelection(account, workspaces);
        }

        TenantEntity tenant = await tenantRepository.GetByIdAsync(target.TenantId, cancellationToken)
            ?? throw new UnauthorizedException(AuthConstants.InvalidCredentialsMessage);

        return await sessionFactory.SignInAsync(account, tenant, workspaces, cancellationToken);
    }

    private LoginResponseDto IssuePasswordResetToken(UserAccountEntity account, string password, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(account.OneTimePasswordHash)
            || !passwordHasher.Verify(password, account.OneTimePasswordHash))
        {
            throw new UnauthorizedException(AuthConstants.InvalidCredentialsMessage);
        }

        if (account.IsOneTimePasswordExpired(utcNow))
        {
            throw new UnauthorizedException(
                "Your one-time password has expired. Ask a company administrator to send a new one.");
        }

        account.EnsureActive();

        JwtTokenResult resetToken = jwtTokenGenerator.GeneratePasswordResetToken(account.Id, account.Email);
        return new LoginResponseDto(
            resetToken.AccessToken,
            resetToken.ExpiresAt,
            RequiresPasswordChange: true,
            RequiresWorkspaceSelection: false,
            account.Id,
            CompanyName: null,
            account.Email,
            account.FullName,
            Workspaces: [],
            Roles: [],
            Products: [],
            Permissions: [],
            "Choose a new password to finish setting up your account.");
    }

    private LoginResponseDto RequireWorkspaceSelection(UserAccountEntity account, IReadOnlyList<WorkspaceDto> workspaces)
    {
        JwtTokenResult selectionToken = jwtTokenGenerator.GenerateWorkspaceSelectionToken(account.Id, account.Email);
        return new LoginResponseDto(
            selectionToken.AccessToken,
            selectionToken.ExpiresAt,
            RequiresPasswordChange: false,
            RequiresWorkspaceSelection: true,
            account.Id,
            CompanyName: null,
            account.Email,
            account.FullName,
            workspaces,
            Roles: [],
            Products: [],
            Permissions: [],
            "Choose the company workspace you want to open.");
    }
}
