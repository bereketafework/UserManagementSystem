// =============================================================================
// FILE    : GetTenantByIdQuery.cs  (+ handler)
// LAYER   : Application -> Central -> External -> Tenant -> GetTenantById
// PURPOSE : Read one tenant; NotFoundException -> 404.
// =============================================================================
using Domain.Central.External.Tenant;
using Domain.Common.Exceptions;
using MediatR;

namespace Application.Central.External.Tenant.GetTenantById;

public sealed record GetTenantByIdQuery(Guid TenantId) : IRequest<TenantDto>;

public sealed class GetTenantByIdQueryHandler(ITenantRepository tenantRepository)
    : IRequestHandler<GetTenantByIdQuery, TenantDto>
{
    public async Task<TenantDto> Handle(GetTenantByIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        TenantEntity tenant = await tenantRepository.GetByIdAsync(request.TenantId, cancellationToken)
            ?? throw new NotFoundException($"Tenant with id '{request.TenantId}' was not found.");

        return tenant.ToDto();
    }
}
