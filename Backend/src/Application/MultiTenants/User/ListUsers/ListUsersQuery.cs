// =============================================================================
// FILE    : ListUsersQuery.cs
// LAYER   : Application -> MultiTenants -> User -> ListUsers
// PURPOSE : Paged, filterable list of the current company's users.
// =============================================================================
using Application.Abstractions.DTOs;
using MediatR;

namespace Application.MultiTenants.User.ListUsers;

public sealed record ListUsersQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    Guid? RoleId = null,
    bool? IsActive = null) : IRequest<PaginatedResponseDto<UserDto>>;
