// =============================================================================
// FILE    : CentralDbConfiguration.cs
// LAYER   : Infrastructure -> Central -> Database
// PURPOSE : `AddCentralDb()` - registers CentralDbContext (Npgsql + audit
//           interceptor), ICentralUnitOfWork and all CENTRAL repositories.
// WHY     : The central connection string is STATIC (appsettings
//           ConnectionStrings:CentralDatabase), so the normal AddDbContext is
//           enough. Fails fast at startup if the connection string is missing.
// ADD     : register new central repositories at the bottom.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Domain.Central.Subscription;
using Infrastructure.Central.Account;
using Infrastructure.Central.External.Tenant;
using Infrastructure.Central.Subscription;
using Infrastructure.Common.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Infrastructure.Central.Database;

public static class CentralDbConfiguration
{
    public static IServiceCollection AddCentralDb(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("CentralDatabase")
            ?? throw new InvalidOperationException("Connection string 'CentralDatabase' is not configured.");

        services.TryAddScoped<AuditableEntitySaveChangesInterceptor>();
        services.AddDbContext<CentralDbContext>((serviceProvider, options) =>
        {
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditableEntitySaveChangesInterceptor>());
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(CentralDbContext).Assembly.FullName));
        });

        // Unit of work for the central database
        services.AddScoped<ICentralUnitOfWork, CentralUnitOfWork>();

        // Central repositories
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IUserAccountRepository, UserAccountRepository>();
        services.AddScoped<ITenantMembershipRepository, TenantMembershipRepository>();
        services.AddScoped<ITenantSubscriptionRepository, TenantSubscriptionRepository>();

        return services;
    }
}
