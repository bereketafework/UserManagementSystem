// =============================================================================
// FILE    : ListProductsQuery.cs
// LAYER   : Application -> Central -> Subscription -> ListProducts
// PURPOSE : Public list of products a company can subscribe to (registration
//           page). The always-included platform product is not listed.
// =============================================================================
using MediatR;

namespace Application.Central.Subscription.ListProducts;

public sealed record ListProductsQuery : IRequest<IReadOnlyList<ProductDto>>;
