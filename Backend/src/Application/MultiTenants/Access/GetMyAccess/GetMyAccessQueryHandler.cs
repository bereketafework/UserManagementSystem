// =============================================================================
// FILE    : GetMyAccessQueryHandler.cs
// LAYER   : Application -> MultiTenants -> Access -> GetMyAccess
// PURPOSE : Builds MyAccessDto. Every subscribable product is listed so a
//           client can tell "not bought by the company" from "bought, but
//           this person has no permission in it".
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Domain.Central.Subscription;
using Domain.Common.Access;
using Domain.Common.Exceptions;
using MediatR;

namespace Application.MultiTenants.Access.GetMyAccess;

public sealed class GetMyAccessQueryHandler(
    IAccessControlService accessControl,
    ITenantRepository tenantRepository,
    ITenantContext tenantContext) : IRequestHandler<GetMyAccessQuery, MyAccessDto>
{
    public async Task<MyAccessDto> Handle(GetMyAccessQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        TenantEntity tenant = await tenantRepository.GetByIdAsync(tenantContext.TenantId, cancellationToken)
            ?? throw new ForbiddenException("Your company workspace was not found.");

        AccessSnapshot access = await accessControl.GetCurrentUserAccessAsync(cancellationToken);
        IReadOnlySet<string> subscribed = await accessControl.GetSubscribedProductsAsync(cancellationToken);
        IReadOnlyList<TenantSubscriptionEntity> subscriptions = await accessControl.GetSubscriptionsAsync(cancellationToken);

        IReadOnlyList<ProductAccessDto> products =
        [
            .. ProductCatalog.Subscribable.Select(product => new ProductAccessDto(
                product.Code,
                product.Name,
                product.Description,
                Subscribed: subscribed.Contains(product.Code),
                Accessible: access.Products.Contains(product.Code),
                ExpiresAt: subscribed.Contains(product.Code)
                    ? subscriptions.FirstOrDefault(s => s.ProductCode == product.Code)?.ExpiresAt
                    : null)),
        ];

        return new MyAccessDto(access.UserId, tenant.DisplayName, access.Roles, access.SortedPermissions(), products);
    }
}
