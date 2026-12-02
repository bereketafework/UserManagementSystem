// =============================================================================
// FILE    : ListWorkspacesQuery.cs
// LAYER   : Application -> MultiTenants -> Auth -> ListWorkspaces
// PURPOSE : The active companies of the signed-in account (workspace picker
//           and workspace switcher).
// =============================================================================
using Application.MultiTenants.Auth.Login;
using MediatR;

namespace Application.MultiTenants.Auth.ListWorkspaces;

public sealed record ListWorkspacesQuery : IRequest<IReadOnlyList<WorkspaceDto>>;
