// =============================================================================
// FILE    : TenantConnectionStringHelper.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : ONE function that builds a tenant connection string:
//             - SharedDatabaseServer = true  -> shared server from TenantDbOptions
//             - SharedDatabaseServer = false -> tenant's dedicated server
//                                                (DbHost/DbPort/DbUsername/...)
//           `BuildAdminConnectionString` targets the `postgres` maintenance DB
//           (needed to CREATE / DROP DATABASE).
// WHY     : Previously duplicated in several classes; one helper = one place
//           to change pooling or SSL settings for all tenants.
// =============================================================================
using Domain.Central.External.Tenant;
using Npgsql;

namespace Infrastructure.MultiTenants.Database.Services;

public static class TenantConnectionStringHelper
{
    public static string BuildConnectionString(TenantEntity tenant, TenantDbOptions options)
    {
        return Build(tenant, options, tenant.Name);
    }

    public static string BuildAdminConnectionString(TenantEntity tenant, TenantDbOptions options)
    {
        return Build(tenant, options, "postgres");
    }

    private static string Build(TenantEntity tenant, TenantDbOptions options, string databaseName)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        ArgumentNullException.ThrowIfNull(options);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Database = databaseName,
            Pooling = true,
        };

        if (tenant.SharedDatabaseServer)
        {
            builder.Host = options.Host;
            builder.Port = options.Port;
            builder.Username = options.Username;
            builder.Password = options.Password;
            return builder.ConnectionString;
        }

        if (string.IsNullOrWhiteSpace(tenant.DbHost) || tenant.DbPort is null
            || string.IsNullOrWhiteSpace(tenant.DbUsername) || string.IsNullOrWhiteSpace(tenant.DbPassword))
        {
            throw new InvalidOperationException($"Incomplete dedicated database configuration for tenant '{tenant.TenantId}'.");
        }

        builder.Host = tenant.DbHost;
        builder.Port = tenant.DbPort.Value;
        builder.Username = tenant.DbUsername;
        builder.Password = tenant.DbPassword;
        return builder.ConnectionString;
    }
}
