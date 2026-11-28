// =============================================================================
// FILE    : TenantDatabaseProvisioner.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : Lifecycle of a tenant database:
//             ProvisionAsync   -> CREATE DATABASE (if missing) + migrate
//             MigrateAsync     -> apply pending tenant migrations
//             DeprovisionAsync -> terminate connections + DROP DATABASE
// WHY     : Called by CreateTenantConsumer (new tenant) and
//           TenantMigrationRunner (deployments). Works for shared AND
//           dedicated database servers.
// EXTEND  : add reference-data seeding after MigrateAsync if your service needs
//           default rows per tenant (e.g. an ITenantDataSeeder you add).
// =============================================================================
using System.Globalization;
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Infrastructure.Central.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Infrastructure.MultiTenants.Database.Services;

public sealed class TenantDatabaseProvisioner(
    CentralDbContext centralDb,
    TenantDbOptions options) : ITenantDatabaseProvisioner
{
    public string BuildDatabaseName(int identifier)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{options.DatabasePrefix}{identifier}");
    }

    public async Task ProvisionAsync(Guid tenantId, CancellationToken ct)
    {
        TenantEntity tenant = await GetTenantAsync(tenantId, ct);
        string adminConnection = TenantConnectionStringHelper.BuildAdminConnectionString(tenant, options);

        if (!await DatabaseExistsAsync(adminConnection, tenant.Name, ct))
        {
            await ExecuteAdminCommandAsync(adminConnection, $"CREATE DATABASE {QuoteIdentifier(tenant.Name)}", ct);
        }

        await MigrateAsync(tenant, ct);
    }

    public async Task MigrateAsync(Guid tenantId, CancellationToken ct)
    {
        TenantEntity tenant = await GetTenantAsync(tenantId, ct);
        await MigrateAsync(tenant, ct);
    }

    public async Task DeprovisionAsync(Guid tenantId, CancellationToken ct)
    {
        TenantEntity? tenant = await centralDb.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TenantId == tenantId, ct);
        if (tenant is null || string.IsNullOrWhiteSpace(tenant.Name))
        {
            return;
        }

        string adminConnection = TenantConnectionStringHelper.BuildAdminConnectionString(tenant, options);
        await ExecuteAdminCommandAsync(
            adminConnection,
            $"DROP DATABASE IF EXISTS {QuoteIdentifier(tenant.Name)} WITH (FORCE)",
            ct);
    }

    private async Task MigrateAsync(TenantEntity tenant, CancellationToken ct)
    {
        string connectionString = TenantConnectionStringHelper.BuildConnectionString(tenant, options);

        DbContextOptions<TenantDbContext> dbOptions = new DbContextOptionsBuilder<TenantDbContext>()
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(TenantDbContext).Assembly.FullName))
            .Options;

        await using var tenantDb = new TenantDbContext(dbOptions);
        await tenantDb.Database.MigrateAsync(ct);
    }

    private Task<TenantEntity> GetTenantAsync(Guid tenantId, CancellationToken ct)
    {
        return centralDb.Tenants.AsNoTracking().SingleAsync(t => t.TenantId == tenantId, ct);
    }

    private static async Task<bool> DatabaseExistsAsync(string adminConnection, string databaseName, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(adminConnection);
        await connection.OpenAsync(ct);

        await using var command = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
        command.Parameters.AddWithValue("name", databaseName);

        object? result = await command.ExecuteScalarAsync(ct);
        return result is not null;
    }

    private static async Task ExecuteAdminCommandAsync(string adminConnection, string sql, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(adminConnection);
        await connection.OpenAsync(ct);

        // Identifiers cannot be parameterised in DDL; QuoteIdentifier escapes them safely.
#pragma warning disable CA2100 // Review SQL queries for security vulnerabilities
        await using var command = new NpgsqlCommand(sql, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync(ct);
    }

    private static string QuoteIdentifier(string identifier)
    {
        return "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }
}
