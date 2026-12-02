// =============================================================================
// FILE    : ListUsersQueryHandler.cs
// LAYER   : Application -> MultiTenants -> User -> ListUsers
// PURPOSE : Pages the company's users (tenant DB), then loads the global
//           accounts of that page in ONE central query for the account fields.
// =============================================================================
using Application.Abstractions.DTOs;
using Domain.Central.Account;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.ListUsers;

public sealed class ListUsersQueryHandler(
    IUserRepository userRepository,
    IUserAccountRepository accountRepository) : IRequestHandler<ListUsersQuery, PaginatedResponseDto<UserDto>>
{
    private const int MaxPageSize = 100;

    public async Task<PaginatedResponseDto<UserDto>> Handle(ListUsersQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        int pageNumber = Math.Max(1, request.PageNumber);
        int pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        (IReadOnlyList<UserEntity> items, int total) = await userRepository.SearchPaginatedAsync(
            request.Search,
            request.RoleId,
            request.IsActive,
            pageNumber,
            pageSize,
            cancellationToken);

        IReadOnlyDictionary<Guid, UserAccountEntity> accounts =
            await accountRepository.GetByIdsAsync([.. items.Select(u => u.Id)], cancellationToken);

        IReadOnlyList<UserDto> dtos = [.. items.Select(u => u.ToDto(accounts.GetValueOrDefault(u.Id)))];
        return PaginatedResponseDto<UserDto>.Create(dtos, total, pageNumber, pageSize);
    }
}
