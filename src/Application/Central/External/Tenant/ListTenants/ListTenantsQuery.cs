// =============================================================================
// FILE    : ListTenantsQuery.cs  (+ handler)
// LAYER   : Application -> Central -> External -> Tenant -> ListTenants
// PURPOSE : Paged tenant list, searchable by display/database name and
//           filterable by status. PageSize is capped to protect the database.
// =============================================================================
using Application.Abstractions.DTOs;
using Domain.Central.External.Tenant;
using MediatR;

namespace Application.Central.External.Tenant.ListTenants;

public sealed record ListTenantsQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    TenantStatus? Status = null) : IRequest<PaginatedResponseDto<TenantDto>>;

public sealed class ListTenantsQueryHandler(ITenantRepository tenantRepository)
    : IRequestHandler<ListTenantsQuery, PaginatedResponseDto<TenantDto>>
{
    private const int MaxPageSize = 100;

    public async Task<PaginatedResponseDto<TenantDto>> Handle(ListTenantsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        int pageNumber = Math.Max(request.PageNumber, 1);
        int pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        (IReadOnlyList<TenantEntity> items, int total) = await tenantRepository.SearchPaginatedAsync(
            request.Search,
            request.Status,
            pageNumber,
            pageSize,
            cancellationToken);

        return PaginatedResponseDto<TenantDto>.Create(
            items.Select(tenant => tenant.ToDto()).ToList(),
            total,
            pageNumber,
            pageSize);
    }
}
