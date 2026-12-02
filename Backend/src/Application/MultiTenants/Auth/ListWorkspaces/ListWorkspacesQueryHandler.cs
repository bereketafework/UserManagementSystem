// =============================================================================
// FILE    : ListWorkspacesQueryHandler.cs
// LAYER   : Application -> MultiTenants -> Auth -> ListWorkspaces
// PURPOSE : Reads the caller's active memberships from the central database.
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.MultiTenants.Auth.Login;
using Domain.Central.Account;
using MediatR;

namespace Application.MultiTenants.Auth.ListWorkspaces;

public sealed class ListWorkspacesQueryHandler(
    ICurrentUserAccessor currentUserAccessor,
    ITenantMembershipRepository membershipRepository) : IRequestHandler<ListWorkspacesQuery, IReadOnlyList<WorkspaceDto>>
{
    public async Task<IReadOnlyList<WorkspaceDto>> Handle(ListWorkspacesQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        IReadOnlyList<WorkspaceMembership> memberships = await membershipRepository.ListActiveWorkspacesAsync(
            currentUserAccessor.GetRequiredUserId(),
            cancellationToken);

        return [.. memberships.Select(m => new WorkspaceDto(m.CompanyName))];
    }
}
