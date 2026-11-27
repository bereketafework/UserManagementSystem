// =============================================================================
// FILE    : ListOrdersQueryHandler.cs
// LAYER   : Application -> MultiTenants -> Order -> ListOrders
// PURPOSE : Normalises paging input, asks the repository for one page, and
//           builds PaginatedResponseDto (CurrentPage, TotalPages, From, To...).
// WHY     : Filtering/sorting SQL stays in the repository; page maths stays
//           here; the controller just forwards query-string values.
//           PageSize is capped (MaxPageSize) to protect the database.
// =============================================================================
using Domain.MultiTenants.Order;
using HST.Shared.Dtos.Pagination;
using MediatR;

namespace Application.MultiTenants.Order.ListOrders;

public sealed class ListOrdersQueryHandler(IOrderRepository orderRepository)
    : IRequestHandler<ListOrdersQuery, PaginatedResponseDto<OrderDto>>
{
    private const int MaxPageSize = 100;

    public async Task<PaginatedResponseDto<OrderDto>> Handle(ListOrdersQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        int pageNumber = Math.Max(request.PageNumber, 1);
        int pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        (IReadOnlyList<OrderEntity> items, int total) = await orderRepository.SearchPaginatedAsync(
            request.Search,
            request.Status,
            pageNumber,
            pageSize,
            cancellationToken);

        int from = total == 0 ? 0 : ((pageNumber - 1) * pageSize) + 1;

        return new PaginatedResponseDto<OrderDto>
        {
            CurrentPage = pageNumber,
            PageSize = pageSize,
            TotalCount = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            From = from,
            To = items.Count == 0 ? 0 : from + items.Count - 1,
            Items = items.Select(order => order.ToDto()).ToList(),
        };
    }
}
