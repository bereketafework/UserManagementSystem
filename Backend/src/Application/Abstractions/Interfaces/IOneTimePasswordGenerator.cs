// =============================================================================
// FILE    : IOneTimePasswordGenerator.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Generates cryptographically random one-time passwords (OTP).
// IMPL    : Infrastructure/Security/OneTimePasswordGenerator.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public interface IOneTimePasswordGenerator
{
    string Generate();
}
