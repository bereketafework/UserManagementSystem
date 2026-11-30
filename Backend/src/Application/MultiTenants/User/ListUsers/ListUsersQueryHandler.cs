// =============================================================================
// FILE    : ListUsersQueryHandler.cs
// LAYER   : Application -> MultiTenants -> User -> ListUsers
// PURPOSE : Lists users in the current tenant database with pagination.
// =============================================================================
using Application.Abstractions.DTOs;
using Application.Abstractions.Interfaces;
using Domain.Common.Exceptions;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.ListUsers;

public sealed class ListUsersQueryHandler(
    IUserRepository userRepository) : IRequestHandler<ListUsersQuery, PaginatedResponseDto<UserDto>>
{
    private const int MaxPageSize = 100;

    public async Task<PaginatedResponseDto<UserDto>> Handle(ListUsersQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        int pageNumber = Math.Max(1, request.PageNumber);
        int pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        (IReadOnlyList<UserEntity> items, int total) = await userRepository.SearchPaginatedAsync(
            request.Search,
            request.Role,
            request.IsActive,
            pageNumber,
            pageSize,
            cancellationToken);

        IReadOnlyList<UserDto> dtos = [.. items.Select(u => u.ToDto())];
        return PaginatedResponseDto<UserDto>.Create(dtos, total, pageNumber, pageSize);
    }
}
