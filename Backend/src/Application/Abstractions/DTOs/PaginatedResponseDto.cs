// =============================================================================
// FILE    : PaginatedResponseDto.cs
// LAYER   : Application -> Abstractions -> DTOs
// PURPOSE : Standard response of EVERY list endpoint:
//             { currentPage, pageSize, totalCount, totalPages, from, to, items }
//           `from` / `to` are 1-based row numbers ("Showing 11-20 of 57").
// WHY     : One shape for all lists so every front-end table / pager
//           component works with every endpoint.
// USAGE   : PaginatedResponseDto<OrderDto>.Create(dtos, totalCount, page, size)
// =============================================================================
namespace Application.Abstractions.DTOs;

public sealed class PaginatedResponseDto<T>
{
    public int CurrentPage { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }

    public int TotalPages { get; init; }

    public int From { get; init; }

    public int To { get; init; }

    public IReadOnlyList<T> Items { get; init; } = [];

    public static PaginatedResponseDto<T> Create(IReadOnlyList<T> items, int totalCount, int pageNumber, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        int from = items.Count == 0 ? 0 : (pageNumber - 1) * pageSize + 1;

        return new PaginatedResponseDto<T>
        {
            CurrentPage = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            From = from,
            To = items.Count == 0 ? 0 : from + items.Count - 1,
            Items = items,
        };
    }
}
