// =============================================================================
// FILE    : DependencyInjection.cs
// LAYER   : Infrastructure
// PURPOSE : `services.AddInfrastructure(configuration)` - the single entry
//           point that wires ALL infrastructure services. Called from
//           WebAPI/Program.cs.
// WHY     : Each concern has its own extension method in its own folder
//           (AddCentralDb, AddTenantDb, AddRabbitMq, AddSecurity). This file
//           just composes them, so you can find any registration in seconds.
// NOTE    : Namespace is Microsoft.Extensions.DependencyInjection (common
//           .NET convention) so Program.cs needs no extra `using`.
// =============================================================================
using Infrastructure.Central.Database;
using Infrastructure.Email;
using Infrastructure.Messaging;
using Infrastructure.MultiTenants.Database;
using Infrastructure.Security;
using Microsoft.Extensions.Configuration;

namespace Microsoft.Extensions.DependencyInjection;

public static class InfrastructureDI
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Central DB (static connection string) + central repositories
        services.AddCentralDb(configuration);

        // Tenant DB (connection resolved per request) + tenant repositories
        services.AddTenantDb(configuration);

        // RabbitMQ consumers + Outbox publisher/processor
        services.AddRabbitMq(configuration);

        // Encryption key + password/OTP/JWT security services
        services.AddSecurity(configuration);

        // SMTP email delivery
        services.AddEmail(configuration);

        return services;
    }
}
