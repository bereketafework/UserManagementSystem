// =============================================================================
// FILE    : RolePermissionRules.cs
// LAYER   : Application -> MultiTenants -> Role
// PURPOSE : Shared rules for role create / update:
//             - validators : name / description limits, and every permission
//                            code must exist in PermissionCatalog
//             - handlers   : every permission must belong to a product the
//                            company subscribes to right now (a company that
//                            only bought ERP cannot build an LMS role)
// =============================================================================
using Application.MultiTenants.Access;
using Domain.Common.Access;
using Domain.Common.Exceptions;
using Domain.MultiTenants.Role;
using FluentValidation;

namespace Application.MultiTenants.Role;

internal static class RolePermissionRules
{
    public static void AddRoleRules<T>(
        this AbstractValidator<T> validator,
        Func<T, string> name,
        Func<T, string?> description,
        Func<T, IReadOnlyList<string>> permissions)
    {
        validator.RuleFor(x => name(x))
            .NotEmpty().WithMessage("Role name is required.")
            .MaximumLength(RoleEntity.NameMaxLength)
            .WithMessage($"Role name cannot exceed {RoleEntity.NameMaxLength} characters.")
            .OverridePropertyName("Name");

        validator.RuleFor(x => description(x))
            .MaximumLength(RoleEntity.DescriptionMaxLength)
            .WithMessage($"Description cannot exceed {RoleEntity.DescriptionMaxLength} characters.")
            .OverridePropertyName("Description");

        validator.RuleFor(x => permissions(x))
            .NotNull().WithMessage("Permissions are required (use an empty list for none).")
            .Must(codes => codes is null || codes.All(PermissionCatalog.IsKnown))
            .WithMessage((_, codes) =>
                $"Unknown permission(s): {string.Join(", ", codes.Where(code => !PermissionCatalog.IsKnown(code)))}.")
            .OverridePropertyName("Permissions");
    }

    public static async Task EnsureProductsAreSubscribedAsync(
        IAccessControlService accessControl,
        IEnumerable<string> permissionCodes,
        CancellationToken cancellationToken)
    {
        IReadOnlySet<string> subscribed = await accessControl.GetSubscribedProductsAsync(cancellationToken);

        PermissionDefinition? notSubscribed = permissionCodes
            .Select(PermissionCatalog.Find)
            .OfType<PermissionDefinition>()
            .FirstOrDefault(permission => !subscribed.Contains(permission.ProductCode));

        if (notSubscribed is not null)
        {
            string productName = ProductCatalog.Find(notSubscribed.ProductCode)?.Name ?? notSubscribed.ProductCode;
            throw new BadRequestException(
                $"Permission '{notSubscribed.Code}' belongs to {productName}, which your company has not subscribed to.");
        }
    }
}
