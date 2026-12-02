// =============================================================================
// FILE    : TenantMembershipEntity.cs
// LAYER   : Domain -> Central -> Account
// PURPOSE : "This account belongs to this company" - one row per (account,
//           company) pair in the CENTRAL database.
// WHY     : Sign-in must list a person's companies without opening every
//           tenant database. The tenant database (UserEntity) stays the
//           authority; IsActive here mirrors UserEntity.IsActive so inactive
//           companies are not offered in the workspace list.
// =============================================================================
using Domain.Common;

namespace Domain.Central.Account;

public sealed class TenantMembershipEntity : BaseEntity
{
    // Used by EF Core when hydrating rows from the database.
    private TenantMembershipEntity()
    {
    }

    private TenantMembershipEntity(Guid userAccountId, Guid tenantId)
    {
        UserAccountId = userAccountId;
        TenantId = tenantId;
        IsActive = true;
    }

    public Guid UserAccountId { get; private set; }

    public Guid TenantId { get; private set; }

    public bool IsActive { get; private set; }

    public static TenantMembershipEntity Create(Guid userAccountId, Guid tenantId)
    {
        if (userAccountId == Guid.Empty)
        {
            throw new ArgumentException("An account id is required.", nameof(userAccountId));
        }

        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("A tenant id is required.", nameof(tenantId));
        }

        return new TenantMembershipEntity(userAccountId, tenantId);
    }

    public void SetActive(bool isActive) => IsActive = isActive;
}
