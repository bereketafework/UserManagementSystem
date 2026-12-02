// =============================================================================
// FILE    : RoleEntity.cs
// LAYER   : Domain -> MultiTenants -> Role
// PURPOSE : A named set of permissions inside ONE company (tenant database).
//           The same person can hold different roles in different companies
//           because every company keeps its own roles and assignments.
// KINDS   : System roles (SystemRoles) are seeded by migration and read-only.
//           Custom roles are created by the company.
// NOTE    : Stored permission codes are not filtered by subscriptions here -
//           AccessEvaluator drops the ones whose product is not subscribed, so
//           a role "wakes up" again when the company renews the product.
// =============================================================================
using Domain.Common;
using Domain.Common.Access;
using Domain.Common.Exceptions;

namespace Domain.MultiTenants.Role;

public sealed class RoleEntity : BaseEntity
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    // Used by EF Core when hydrating rows from the database.
    private RoleEntity()
    {
        Name = string.Empty;
    }

    private RoleEntity(string name, string? description, IReadOnlyList<string> permissions)
    {
        Name = name;
        Description = description;
        Permissions = permissions;
    }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public bool IsSystem { get; private set; }

    // Administrator: every permission of every subscribed product, including
    // products the company buys later.
    public bool GrantsAllPermissions { get; private set; }

    public IReadOnlyList<string> Permissions { get; private set; } = [];

    public static RoleEntity Create(string name, string? description, IEnumerable<string> permissions)
    {
        return new RoleEntity(
            DomainGuard.RequiredText(name, nameof(Name), NameMaxLength),
            DomainGuard.OptionalText(description, nameof(Description), DescriptionMaxLength),
            NormalizePermissions(permissions));
    }

    public void Update(string name, string? description, IEnumerable<string> permissions)
    {
        EnsureEditable();
        Name = DomainGuard.RequiredText(name, nameof(Name), NameMaxLength);
        Description = DomainGuard.OptionalText(description, nameof(Description), DescriptionMaxLength);
        Permissions = NormalizePermissions(permissions);
    }

    public override void MarkAsDeleted(Guid? deletedBy = null)
    {
        EnsureEditable();
        base.MarkAsDeleted(deletedBy);
    }

    public void EnsureEditable()
    {
        if (IsSystem)
        {
            throw new BadRequestException($"'{Name}' is a system role and cannot be changed or deleted.");
        }
    }

    private static List<string> NormalizePermissions(IEnumerable<string> permissions)
    {
        ArgumentNullException.ThrowIfNull(permissions);

        var normalized = new List<string>();
        foreach (string code in permissions)
        {
            PermissionDefinition permission = PermissionCatalog.Find(code)
                ?? throw new BadRequestException($"Unknown permission '{code}'.");

            if (!normalized.Contains(permission.Code, StringComparer.Ordinal))
            {
                normalized.Add(permission.Code);
            }
        }

        normalized.Sort(StringComparer.Ordinal);
        return normalized;
    }
}
