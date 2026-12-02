// =============================================================================
// FILE    : TenantDbConfiguration.cs
// LAYER   : Infrastructure -> MultiTenants -> Database
// PURPOSE : `AddTenantDb()` - registers the whole multi-tenant machinery and
//           every TENANT repository.
// WHAT IS REGISTERED (all Scoped = per request)
//   TenantDbOptions               <- appsettings "TenantDatabase" section
//   ITenantContextResolver        HttpTenantContextResolver  (JWT / header)
//   ITenantContext                TenantContextAccessor
//   ITenantConnectionStringProvider TenantConnectionStringProvider
//   TenantDbContextFactory        builds TenantDbContext for current tenant
//   TenantUnitOfWork / ITenantUnitOfWork (same instance)
//   ITenantDatabaseProvisioner, ITenantMigrationRunner
//   Feature repositories          <- ADD NEW REPOSITORIES AT THE BOTTOM
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.MultiTenants.Branding;
using Domain.MultiTenants.Role;
using Domain.MultiTenants.User;
using Infrastructure.Common.Database;
using Infrastructure.MultiTenants.Branding;
using Infrastructure.MultiTenants.Database.Services;
using Infrastructure.MultiTenants.Role;
using Infrastructure.MultiTenants.User;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Infrastructure.MultiTenants.Database;

public static class TenantDbConfiguration
{
    public static IServiceCollection AddTenantDb(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Options: shared Postgres server used by "shared database" tenants
        services.Configure<TenantDbOptions>(configuration.GetSection(TenantDbOptions.SectionName));
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<TenantDbOptions>>().Value);

        // Tenant resolution + connection
        services.AddHttpContextAccessor();
        services.TryAddScoped<AuditableEntitySaveChangesInterceptor>();
        services.AddScoped<ITenantContextResolver, HttpTenantContextResolver>();
        services.AddScoped<ITenantContext, TenantContextAccessor>();
        services.AddScoped<ITenantExecutionContext, TenantExecutionContext>();
        services.AddScoped<ITenantConnectionStringProvider, TenantConnectionStringProvider>();
        services.AddScoped<TenantDbContextFactory>();

        // Unit of work (concrete type for repositories, interface for handlers)
        services.AddScoped<TenantUnitOfWork>();
        services.AddScoped<ITenantUnitOfWork>(sp => sp.GetRequiredService<TenantUnitOfWork>());

        // Provisioning + migrations
        services.AddScoped<ITenantDatabaseProvisioner, TenantDatabaseProvisioner>();
        services.AddScoped<ITenantMigrationRunner, TenantMigrationRunner>();

        // ---- Tenant repositories (one line per feature) ----
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<ICompanyBrandingRepository, CompanyBrandingRepository>();

        return services;
    }
}
