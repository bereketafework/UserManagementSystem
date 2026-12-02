// =============================================================================
// FILE    : RegisterUserCommandHandler.cs
// LAYER   : Application -> MultiTenants -> User -> RegisterUser
// PURPOSE : Invites a person to the current company:
//             1. find the global account by email, or create one with a
//                one-time password (central DB)
//             2. add / reactivate the company membership (central DB)
//             3. add the company user with its roles, or restore a user that
//                was removed earlier (tenant DB)
//             4. email: one-time password for a new account, "sign in with
//                your existing password" for an existing one
//           Both databases commit only after the email was handed over.
// SECURITY: An existing account's password is never touched by a company.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Common;
using Application.Common.Email;
using Application.MultiTenants.Auth;
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using Domain.MultiTenants.Role;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.RegisterUser;

public sealed class RegisterUserCommandHandler(
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IUserAccountRepository accountRepository,
    ITenantMembershipRepository membershipRepository,
    ITenantRepository tenantRepository,
    ITenantContext tenantContext,
    ICentralUnitOfWork centralUnitOfWork,
    ITenantUnitOfWork tenantUnitOfWork,
    IOneTimePasswordGenerator otpGenerator,
    IPasswordHasher passwordHasher,
    IEmailSender emailSender) : IRequestHandler<RegisterUserCommand, UserDto>
{
    public async Task<UserDto> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid tenantId = tenantContext.TenantId;
        TenantEntity tenant = await tenantRepository.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new ForbiddenException("Your company workspace was not found.");

        string email = UserAccountEntity.NormalizeEmail(request.Email);
        IReadOnlyList<RoleEntity> roles = await UserRoleRules.LoadRolesAsync(roleRepository, request.RoleIds, cancellationToken);

        UserAccountEntity? account = await accountRepository.GetByEmailAsync(email, cancellationToken);
        UserEntity? existingUser = account is null
            ? null
            : await userRepository.GetByIdIncludingDeletedAsync(account.Id, cancellationToken);

        if (existingUser is { IsDeleted: false })
        {
            throw new ConflictException($"A user with email '{email}' already exists in this company.");
        }

        // A new account - or one that never finished setup - gets a (fresh) one-time password.
        bool isNewAccount = account is null;
        string? oneTimePassword = null;
        if (account is null || account.MustChangePassword)
        {
            oneTimePassword = otpGenerator.Generate();
            string otpHash = passwordHasher.Hash(oneTimePassword);
            DateTime expiresAt = DateTime.UtcNow.AddHours(AuthConstants.OneTimePasswordExpiryHours);

            if (account is null)
            {
                account = UserAccountEntity.Create(email, request.FullName, otpHash, expiresAt);
            }
            else
            {
                account.ReissueOneTimePassword(otpHash, expiresAt);
            }
        }

        UserAccountEntity invited = account;
        UserEntity user = existingUser ?? UserEntity.Create(invited.Id, invited.Email, request.FullName, roles);

        await CrossDatabaseTransaction.ExecuteAsync(centralUnitOfWork, tenantUnitOfWork, async () =>
        {
            if (isNewAccount)
            {
                await accountRepository.AddAsync(invited, cancellationToken);
            }
            else if (oneTimePassword is not null)
            {
                await accountRepository.UpdateAsync(invited, cancellationToken);
            }

            await AddOrReactivateMembershipAsync(invited.Id, tenantId, cancellationToken);

            if (existingUser is null)
            {
                await userRepository.AddAsync(user, cancellationToken);
            }
            else
            {
                existingUser.Rejoin(request.FullName, roles);
                await userRepository.UpdateAsync(existingUser, cancellationToken);
            }
        },
        beforeCommit: async () =>
        {
            string[] roleNames = [.. roles.Select(r => r.Name)];
            EmailMessage message = oneTimePassword is null
                ? TenantEmailTemplates.BuildAddedToCompanyEmail(tenant.DisplayName, invited.Email, user.FullName, roleNames)
                : TenantEmailTemplates.BuildUserInvitationOtpEmail(
                    tenant.DisplayName,
                    invited.Email,
                    user.FullName,
                    roleNames,
                    oneTimePassword,
                    AuthConstants.OneTimePasswordExpiryHours);

            await emailSender.SendAsync(message, cancellationToken);
        }, cancellationToken);

        return user.ToDto(invited);
    }

    private async Task AddOrReactivateMembershipAsync(Guid accountId, Guid tenantId, CancellationToken cancellationToken)
    {
        TenantMembershipEntity? membership = await membershipRepository.GetAsync(accountId, tenantId, cancellationToken);
        if (membership is null)
        {
            await membershipRepository.AddAsync(TenantMembershipEntity.Create(accountId, tenantId), cancellationToken);
            return;
        }

        membership.SetActive(true);
        await membershipRepository.UpdateAsync(membership, cancellationToken);
    }
}
