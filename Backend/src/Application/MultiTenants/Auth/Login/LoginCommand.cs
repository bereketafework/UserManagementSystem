// =============================================================================
// FILE    : LoginCommand.cs
// LAYER   : Application -> MultiTenants -> Auth -> Login
// PURPOSE : Authenticates a user of the company identified by its name.
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Auth.Login;

public sealed record LoginCommand(
    string CompanyName,
    string Email,
    string Password) : IRequest<LoginResponseDto>;
