// =============================================================================
// FILE    : UserEntity.cs
// LAYER   : Domain -> MultiTenants -> User
// PURPOSE : A person's membership profile inside ONE company (tenant database):
//           display name, roles and whether they may still enter the company.
// IDENTITY: Id = the global UserAccountEntity.Id (central database), so the
//           JWT `user_id`, this row and audit columns all name the same person.
//           Credentials (password, one-time password) live on the account.
// =============================================================================
using Domain.Central.Account;
using Domain.Common;
using Domain.Common.Exceptions;
using Domain.MultiTenants.Role;

namespace Domain.MultiTenants.User;

public sealed class UserEntity : BaseEntity
{
    public const int EmailMaxLength = UserAccountEntity.EmailMaxLength;
    public const int FullNameMaxLength = UserAccountEntity.FullNameMaxLength;

    private readonly List<RoleEntity> _roles = [];

    // Used by EF Core when hydrating rows from the database.
    private UserEntity()
    {
        Email = string.Empty;
        FullName = string.Empty;
    }

    private UserEntity(Guid accountId, string email, string fullName)
    {
        Id = accountId;
        Email = email;
        FullName = fullName;
        IsActive = true;
    }

    public string Email { get; private set; }

    public string FullName { get; private set; }

    public bool IsActive { get; private set; }

    // Last time the person entered THIS company.
    public DateTime? LastLoginAt { get; private set; }

    public IReadOnlyCollection<RoleEntity> Roles => _roles.AsReadOnly();

    public static UserEntity Create(Guid accountId, string email, string fullName, IReadOnlyCollection<RoleEntity> roles)
    {
        if (accountId == Guid.Empty)
        {
            throw new ArgumentException("An account id is required.", nameof(accountId));
        }

        var user = new UserEntity(
            accountId,
            UserAccountEntity.NormalizeEmail(email),
            DomainGuard.RequiredText(fullName, nameof(FullName), FullNameMaxLength));

        user.AssignRoles(roles);
        return user;
    }

    // A person who was removed from the company is invited again.
    public void Rejoin(string fullName, IReadOnlyCollection<RoleEntity> roles)
    {
        Restore();
        FullName = DomainGuard.RequiredText(fullName, nameof(FullName), FullNameMaxLength);
        IsActive = true;
        AssignRoles(roles);
    }

    public void Update(string? fullName, bool? isActive)
    {
        if (fullName is not null)
        {
            FullName = DomainGuard.RequiredText(fullName, nameof(FullName), FullNameMaxLength);
        }

        if (isActive.HasValue)
        {
            IsActive = isActive.Value;
        }
    }

    public void AssignRoles(IReadOnlyCollection<RoleEntity> roles)
    {
        ArgumentNullException.ThrowIfNull(roles);
        if (roles.Count == 0)
        {
            throw new BadRequestException("A user needs at least one role.");
        }

        _roles.RemoveAll(existing => roles.All(role => role.Id != existing.Id));
        foreach (RoleEntity role in roles.Where(role => _roles.TrueForAll(existing => existing.Id != role.Id)))
        {
            _roles.Add(role);
        }
    }

    public bool HasRole(Guid roleId) => _roles.Exists(role => role.Id == roleId);

    public void RecordLogin(DateTime utcNow)
    {
        EnsureActive();
        LastLoginAt = DomainGuard.ToUtc(utcNow);
    }

    public void EnsureActive()
    {
        if (!IsActive)
        {
            throw new ForbiddenException("Your access to this company has been deactivated.");
        }
    }
}
