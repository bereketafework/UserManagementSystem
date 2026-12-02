// =============================================================================
// FILE    : SelectWorkspaceCommand.cs
// LAYER   : Application -> MultiTenants -> Auth -> SelectWorkspace
// PURPOSE : Exchanges a workspace-selection token (right after login) or an
//           access token (switching companies) for an access token of the
//           named company. No password is needed - the token proves identity.
// =============================================================================
using Application.MultiTenants.Auth.Login;
using MediatR;

namespace Application.MultiTenants.Auth.SelectWorkspace;

public sealed record SelectWorkspaceCommand(string CompanyName) : IRequest<LoginResponseDto>;
