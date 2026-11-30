// =============================================================================
// FILE    : SecurityConfiguration.cs
// LAYER   : Infrastructure -> Security
// PURPOSE : `AddSecurity()` - validates encryption and JWT configuration and
//           registers hashing, OTP, and JWT token services.
// =============================================================================
using System.Text;
using Application.Abstractions.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Security;

public static class SecurityConfiguration
{
    private const int MinimumJwtKeyBytes = 32;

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

        IConfigurationSection jwtSection = configuration.GetSection(JwtOptions.SectionName);
        JwtOptions? jwtOptions = jwtSection.Get<JwtOptions>();
        if (jwtOptions is null || string.IsNullOrWhiteSpace(jwtOptions.SecretKey))
        {
            throw new InvalidOperationException("Jwt:SecretKey configuration is missing.");
        }

        if (Encoding.UTF8.GetByteCount(jwtOptions.SecretKey) < MinimumJwtKeyBytes)
        {
            throw new InvalidOperationException("Jwt:SecretKey must be at least 256 bits (32 bytes) long.");
        }

        services.Configure<JwtOptions>(jwtSection);
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IOneTimePasswordGenerator, OneTimePasswordGenerator>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        return services;
    }
}
