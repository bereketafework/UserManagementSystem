// =============================================================================
// FILE    : ListUsersQuery.cs
// LAYER   : Application -> MultiTenants -> User -> ListUsers
// PURPOSE : Paged, searchable, filterable list of users in the current tenant.
// =============================================================================
using Application.Abstractions.DTOs;
using Domain.MultiTenants.User;
using MediatR;

namespace Application.MultiTenants.User.ListUsers;

public sealed record ListUsersQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    UserRole? Role = null,
    bool? IsActive = null) : IRequest<PaginatedResponseDto<UserDto>>;
