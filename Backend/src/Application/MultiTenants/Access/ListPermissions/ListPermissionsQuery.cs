// =============================================================================
// FILE    : ListPermissionsQuery.cs
// LAYER   : Application -> MultiTenants -> Access -> ListPermissions
// PURPOSE : The permission catalog grouped by product, flagged with whether the
//           current company subscribes to each product (for the role editor).
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Access.ListPermissions;

public sealed record ListPermissionsQuery : IRequest<IReadOnlyList<PermissionGroupDto>>;
