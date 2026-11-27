// =============================================================================
// FILE    : SecurityConfiguration.cs
// LAYER   : Infrastructure -> Security
// PURPOSE : `AddSecurity()` - validates and loads the encryption key at
//           startup (fail fast if missing) and registers security services.
// WHY     : A missing key should stop the app at boot, not corrupt data later.
// EXTEND  : register the HST authorization client / token provider here when
//           the service needs permission checks (see STRUCTURE.md "Optional").
// =============================================================================
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Security;

public static class SecurityConfiguration
{
    public static IServiceCollection AddSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        EncryptionOptions? encryptionOptions = configuration.GetSection(EncryptionOptions.SectionName).Get<EncryptionOptions>();
        if (encryptionOptions is null || string.IsNullOrWhiteSpace(encryptionOptions.Key))
        {
            throw new InvalidOperationException("Encryption key is not configured (Encryption:Key).");
        }

        EncryptionService.Initialize(encryptionOptions.Key);

        return services;
    }
}
