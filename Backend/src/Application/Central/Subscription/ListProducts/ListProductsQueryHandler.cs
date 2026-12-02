// =============================================================================
// FILE    : ListProductsQueryHandler.cs
// LAYER   : Application -> Central -> Subscription -> ListProducts
// PURPOSE : Maps ProductCatalog.Subscribable to DTOs (no database access).
// =============================================================================
using Domain.Common.Access;
using MediatR;

namespace Application.Central.Subscription.ListProducts;

public sealed class ListProductsQueryHandler : IRequestHandler<ListProductsQuery, IReadOnlyList<ProductDto>>
{
    public Task<IReadOnlyList<ProductDto>> Handle(ListProductsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        IReadOnlyList<ProductDto> products = [.. ProductCatalog.Subscribable.Select(p => p.ToDto())];
        return Task.FromResult(products);
    }
}
