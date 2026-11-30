// =============================================================================
// FILE    : EncryptionOptions.cs
// LAYER   : Infrastructure -> Security
// PURPOSE : Binds appsettings "Encryption:Key" (Base64, 32 bytes = AES-256).
// SECURITY: Real keys come from environment variables / secret store
//           (Encryption__Key), never from committed appsettings files.
// =============================================================================
namespace Infrastructure.Security;

public sealed class EncryptionOptions
{
    public const string SectionName = "Encryption";

    public string Key { get; set; } = string.Empty;
}
