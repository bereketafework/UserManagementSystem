// =============================================================================
// FILE    : ListPermissionsQueryHandler.cs
// LAYER   : Application -> MultiTenants -> Access -> ListPermissions
// PURPOSE : Groups PermissionCatalog by product in catalog order.
// =============================================================================
using Domain.Common.Access;
using MediatR;

namespace Application.MultiTenants.Access.ListPermissions;

public sealed class ListPermissionsQueryHandler(IAccessControlService accessControl)
    : IRequestHandler<ListPermissionsQuery, IReadOnlyList<PermissionGroupDto>>
{
    public async Task<IReadOnlyList<PermissionGroupDto>> Handle(ListPermissionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        IReadOnlySet<string> subscribed = await accessControl.GetSubscribedProductsAsync(cancellationToken);

        return
        [
            .. ProductCatalog.All.Select(product => new PermissionGroupDto(
                product.Code,
                product.Name,
                subscribed.Contains(product.Code),
                [.. PermissionCatalog.ForProduct(product.Code).Select(p => new PermissionDto(p.Code, p.Name, p.Description))])),
        ];
    }
}
