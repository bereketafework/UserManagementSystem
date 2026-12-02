// =============================================================================
// FILE    : LoginCommand.cs
// LAYER   : Application -> MultiTenants -> Auth -> Login
// PURPOSE : Signs a person in with their global account. CompanyName is
//           optional: given (or when the account has exactly one company) the
//           response carries an access token for that company; otherwise a
//           workspace-selection token and the list of companies.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Auth.Login;

public sealed record LoginCommand(
    string Email,
    string Password,
    string? CompanyName = null) : IRequest<LoginResponseDto>;
