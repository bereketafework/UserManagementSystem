// =============================================================================
// FILE    : IPasswordHasher.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Hashes and verifies passwords and one-time passwords (OTP).
// IMPL    : Infrastructure/Security/PasswordHasher.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string passwordHash);
}
